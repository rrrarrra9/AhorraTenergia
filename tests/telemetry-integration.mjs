import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { randomBytes, randomUUID } from 'node:crypto';
import { setTimeout } from 'node:timers/promises';
import { fileURLToPath } from 'node:url';

const cwd = fileURLToPath(new URL('../', import.meta.url));
const project = 'ate-integration-' + randomUUID();
const token = randomBytes(32).toString('hex');
const env = {
  ...process.env,
  AHORRA_DB_ADMIN_PASSWORD: randomBytes(32).toString('hex'),
  AHORRA_DB_PASSWORD: randomBytes(32).toString('hex'),
  AHORRA_TELEMETRY_TOKEN: token,
  AHORRA_HTTP_PORT: '0',
};

function compose(...args) {
  const result = spawnSync('docker', ['compose', '-p', project, ...args], {
    cwd, env, encoding: 'utf8', stdio: ['ignore', 'pipe', 'inherit'],
  });
  if (result.error) throw result.error;
  assert.equal(result.status, 0, 'Docker Compose falló: ' + args[0] + '\n' + result.stdout);
  return result.stdout.trim();
}

const sample = {
  homeId: 'home-01',
  deviceId: 'esp32-01',
  timestamp: '2026-11-29T12:34:56Z',
  consumptionPowerKw: 3.5,
  solarProductionPowerKw: 1.5,
  batteryLevelPercent: 47.25,
  batteryPowerKw: -0.5,
  gridPowerKw: 2.5,
};
const expectedReading = {
  ...sample,
  timestamp: '2026-11-29T12:34:56+00:00',
  electricityPriceEurKwh: 0.18,
  systemMode: 'automatic',
};
const authenticated = { Authorization: 'Bearer ' + token };
let baseUrl;

async function request(path, status, { body, headers } = {}) {
  const response = await fetch(baseUrl + path, {
    method: body === undefined ? 'GET' : 'POST',
    headers: body === undefined ? headers : { 'Content-Type': 'application/json', ...headers },
    body: typeof body === 'string' ? body : JSON.stringify(body),
    signal: AbortSignal.timeout(20_000),
  });
  assert.equal(response.status, status, path + ' devolvió un estado inesperado.');
  console.log(path + ' -> HTTP ' + status);
  return response;
}

async function waitHealthy() {
  for (let attempt = 0; attempt < 45; attempt++) {
    try {
      assert.deepEqual(await (await request('/api/health', 200)).json(), { status: 'ok' });
      return;
    } catch {
      await setTimeout(1000);
    }
  }
  assert.fail('La API no recuperó el estado saludable.');
}

try {
  compose('up', '--build', '-d');
  baseUrl = 'http://' + compose('port', 'app', '8080');
  await waitHealthy();
  await request('/', 200);

  const initial = await (await request('/api/energy/history?limit=20', 200)).json();
  assert.equal(initial.length, 3);

  const challenge = await request('/api/telemetry', 401, { body: sample });
  assert.equal(challenge.headers.get('WWW-Authenticate'), 'Bearer');
  await request('/api/telemetry', 401, { body: sample, headers: { Authorization: 'Bearer invalid' } });
  await request('/api/telemetry', 401, { body: sample, headers: { Authorization: 'Basic ' + token } });
  await request('/api/telemetry', 401, { body: '{' });

  const invalidBodies = [
    '{',
    { ...sample, batteryLevelPercent: 150 },
    { ...sample, deviceId: 'esp32-02' },
    { ...sample, homeId: 'home-02' },
    { ...sample, timestamp: '2026-11-29T12:34:56+01:00' },
    { ...sample, systemMode: 'manual' },
  ];
  for (const body of invalidBodies) {
    await request('/api/telemetry', 400, { body, headers: authenticated });
  }
  await request('/api/energy/history?limit=201', 400);
  await request('/api/energy/history?limit=1&limit=2', 400);
  assert.deepEqual(await (await request('/api/energy/history', 200)).json(), initial);

  const created = await request('/api/telemetry', 201, { body: sample, headers: authenticated });
  assert.equal(created.headers.get('Location'), '/api/energy/current');
  assert.deepEqual(await created.json(), expectedReading);
  assert.deepEqual(await (await request('/api/energy/current', 200)).json(), expectedReading);

  compose('restart', 'app');
  baseUrl = 'http://' + compose('port', 'app', '8080');
  await waitHealthy();
  assert.deepEqual(await (await request('/api/energy/current', 200)).json(), expectedReading);
  const history = await (await request('/api/energy/history?limit=2', 200)).json();
  assert.deepEqual(history, [initial.at(-1), expectedReading]);

  // Simula un dispositivo asociado a otra vivienda en la base de datos de prueba.
  const sql = statement => compose('exec', '-T', 'db', 'psql', '-U', 'postgres',
    '-d', 'ahorratenergia', '-v', 'ON_ERROR_STOP=1', '-c', statement);
  sql("INSERT INTO energy.homes VALUES ('home-02'); UPDATE energy.devices SET home_id = 'home-02' WHERE id = 'esp32-01';");
  await request('/api/telemetry', 403, { body: sample, headers: authenticated });
  sql("UPDATE energy.devices SET home_id = 'home-01' WHERE id = 'esp32-01';");

  compose('stop', 'db');
  await request('/api/health', 503);
  await request('/api/energy/current', 503);
  await request('/api/telemetry', 503, { body: sample, headers: authenticated });
  compose('start', 'db');
  await waitHealthy();
  assert.deepEqual(await (await request('/api/energy/history', 200)).json(), [...initial, expectedReading]);
  console.log('Pruebas de integración superadas.');
} finally {
  compose('down', '--volumes');
}

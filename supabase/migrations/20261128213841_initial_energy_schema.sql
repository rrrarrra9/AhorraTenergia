create schema energy;
create role ahorratenergia_api nologin;

create table energy.homes (
    id text primary key
);

create table energy.devices (
    id text primary key,
    home_id text not null references energy.homes (id)
);

create table energy.energy_measurements (
    id bigint generated always as identity primary key,
    device_id text not null references energy.devices (id),
    timestamp timestamptz not null,
    consumption_power_kw numeric not null check (consumption_power_kw >= 0),
    solar_production_power_kw numeric not null check (solar_production_power_kw >= 0),
    battery_level_percent numeric not null check (battery_level_percent between 0 and 100),
    battery_power_kw numeric not null,
    grid_power_kw numeric not null,
    electricity_price_eur_kwh numeric not null,
    system_mode text not null
);

create index devices_home_id_idx on energy.devices (home_id);
create index energy_measurements_device_id_idx on energy.energy_measurements (device_id);
create index energy_measurements_latest_idx on energy.energy_measurements (timestamp desc, id desc);

alter table energy.homes enable row level security;
alter table energy.devices enable row level security;
alter table energy.energy_measurements enable row level security;

grant usage on schema energy to ahorratenergia_api;
grant select on energy.devices to ahorratenergia_api;
grant select, insert on energy.energy_measurements to ahorratenergia_api;
grant usage on sequence energy.energy_measurements_id_seq to ahorratenergia_api;

create policy api_read_devices on energy.devices
    for select to ahorratenergia_api using (true);
create policy api_read_measurements on energy.energy_measurements
    for select to ahorratenergia_api using (true);
create policy api_insert_measurements on energy.energy_measurements
    for insert to ahorratenergia_api with check (true);

insert into energy.homes (id) values ('home-01');
insert into energy.devices (id, home_id) values ('esp32-01', 'home-01');

-- Lecturas simuladas que ya mostraba el backend en memoria.
insert into energy.energy_measurements (
    device_id, timestamp, consumption_power_kw, solar_production_power_kw,
    battery_level_percent, battery_power_kw, grid_power_kw, electricity_price_eur_kwh, system_mode
) values
    ('esp32-01', '2026-11-09T10:00:00Z', 1.5, 0.8, 50, 0.2, 0.5, 0.18, 'automatic'),
    ('esp32-01', '2026-11-09T11:00:00Z', 1.8, 1.2, 55, 0.3, 0.3, 0.18, 'automatic'),
    ('esp32-01', '2026-11-09T12:00:00Z', 2.0, 1.5, 60, 0.4, 0.1, 0.18, 'automatic');

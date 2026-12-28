-- Datos de ejemplo para probar la bitácora y el asistente en SQL Server.
-- Ejecutar después de 01_esquema.sql:
--   sqlcmd -S <host>,1433 -U <usuario> -P <password> -d Gimnasio -i deploy/sql/02_seed_bitacora.sql
-- Fechas relativas a la fecha actual (UTC) para que las consultas "hoy", "ayer" y
-- "últimos 7 días" tengan resultados.

IF EXISTS (SELECT 1 FROM dbo.Bitacora)
BEGIN
    PRINT 'La tabla Bitacora ya tiene registros; no se inserta el seed.';
    RETURN;
END;

DECLARE @hoy DATETIME2 = CAST(GETUTCDATE() AS DATE);

INSERT INTO dbo.Bitacora (usuario, modulo, operacion, entidad, entidad_id, descripcion, detalle, fecha_utc, ruta) VALUES
('ana',      'asistencia',   'REGISTRO',     'Asistencia',            'AS-2001', 'Acceso registrado para socio #104 María López', '{"socioId":104,"socio":"María López","metodo":"QR"}', DATEADD(minute, 1, @hoy), '/asistencia'),
('ana',      'asistencia',   'REGISTRO',     'Asistencia',            'AS-2002', 'Acceso registrado para socio #112 Carlos Ruiz', '{"socioId":112,"socio":"Carlos Ruiz","metodo":"Huella"}', DATEADD(minute, 2, @hoy), '/asistencia'),
('luis',     'pagos',        'REGISTRO',     'Pago',                  'PAG-1045', 'Pago registrado de $850.00 para socio #104 María López, plan Mensual', '{"socioId":104,"monto":850,"metodo":"Tarjeta"}', DATEADD(minute, 3, @hoy), '/pagos'),
('ana',      'clases',       'INSCRIPCION',  'Reserva',               'RES-510', 'Inscripción de socio #112 Carlos Ruiz a la clase Spinning 19:00', '{"socioId":112,"clase":"Spinning","horario":"19:00"}', DATEADD(minute, 4, @hoy), '/clases'),
('carla',    'nutricion',    'ASIGNACION',   'Dieta',                 'DIE-204', 'Dieta hipocalórica de 1500 kcal asignada a socio #104 María López', '{"socioId":104,"dieta":"1500 kcal"}', DATEADD(minute, 5, @hoy), '/nutricion'),
('luis',     'socios',       'ALTA',         'Socio',                 'SOC-131', 'Alta de socio #131 Diego Hernández con plan Básico', '{"socioId":131,"plan":"Básico"}', DATEADD(minute, 6, @hoy), '/socios'),

('ana',      'socios',       'ACTUALIZACION','Socio',                 'SOC-104', 'Actualización de contacto del socio #104 María López', '{"socioId":104,"telefono":"477-555-0104"}', DATEADD(day, -1, DATEADD(hour, 9, @hoy)), '/socios'),
('luis',     'membresias',   'ACTUALIZACION','Membresia',             'MEM-104', 'Renovación de membresía Mensual del socio #104 María López', '{"socioId":104,"plan":"Mensual"}', DATEADD(day, -1, DATEADD(hour, 10, @hoy)), '/membresias'),
('carla',    'entrenadores', 'REGISTRO',     'Evaluacion',            'EVA-104', 'Evaluación física registrada para socio #104 María López con entrenador Bruno', '{"socioId":104,"entrenador":"Bruno","pesoKg":68.4,"grasaPct":24.1}', DATEADD(day, -1, DATEADD(hour, 12, @hoy)), '/entrenadores'),
('ana',      'inventario',   'REGISTRO',     'IncidenciaEquipo',      'EQ-12', 'Falla reportada en caminadora #12: banda desgastada', '{"equipoId":"EQ-12","severidad":"Media"}', DATEADD(day, -1, DATEADD(hour, 17, @hoy)), '/inventario'),
('luis',     'rutinas',      'ASIGNACION',   'Rutina',                'RUT-301', 'Rutina de fuerza 3 días asignada a socio #112 Carlos Ruiz', '{"socioId":112,"rutina":"Fuerza 3 días"}', DATEADD(day, -1, DATEADD(hour, 18, @hoy)), '/rutinas'),
('ana',      'clases',       'ALTA',         'Clase',                 'CLA-22', 'Clase de Yoga programada para mañana 07:00 con instructora Sofía', '{"clase":"Yoga","horario":"07:00","cupo":15}', DATEADD(day, -1, DATEADD(hour, 18, @hoy)), '/clases'),

('ana',      'asistencia',   'REGISTRO',     'Asistencia',            'AS-1990', 'Acceso registrado para socio #104 María López', '{"socioId":104}', DATEADD(day, -2, DATEADD(hour, 8, @hoy)), '/asistencia'),
('luis',     'pagos',        'REGISTRO',     'Pago',                  'PAG-1044', 'Pago registrado de $850.00 para socio #112 Carlos Ruiz, plan Mensual', '{"socioId":112,"monto":850,"metodo":"Efectivo"}', DATEADD(day, -2, DATEADD(hour, 9, @hoy)), '/pagos'),
('carla',    'nutricion',    'REGISTRO',     'Antropometria',         'ANT-112', 'Medición antropométrica registrada para socio #112 Carlos Ruiz: 82.5 kg, 18.2% grasa', '{"socioId":112,"pesoKg":82.5,"grasaPct":18.2}', DATEADD(day, -2, DATEADD(hour, 10, @hoy)), '/nutricion'),
('luis',     'socios',       'ALTA',         'Socio',                 'SOC-130', 'Alta de socio #130 Sofía Ramírez con plan Premium', '{"socioId":130,"plan":"Premium"}', DATEADD(day, -2, DATEADD(hour, 11, @hoy)), '/socios'),
('ana',      'clases',       'BAJA',         'Clase',                 'CLA-18', 'Cancelación de la clase de Pilates de las 18:00 por baja asistencia', '{"clase":"Pilates","motivo":"Baja asistencia"}', DATEADD(day, -2, DATEADD(hour, 16, @hoy)), '/clases'),
('luis',     'inventario',   'ACTUALIZACION','MantenimientoEquipo',   'EQ-12', 'Mantenimiento registrado en caminadora #12', '{"equipoId":"EQ-12","tipo":"Cambio de banda"}', DATEADD(day, -2, DATEADD(hour, 17, @hoy)), '/inventario'),

('carla',    'nutricion',    'ALTA',         'PlanNutricional',       'PLAN-15', 'Plan nutricional "Menú semanal equilibrado" creado', '{"calorias":2000,"objetivo":"Mantenimiento"}', DATEADD(day, -3, DATEADD(hour, 9, @hoy)), '/nutricion'),
('carla',    'nutricion',    'ASIGNACION',   'Dieta',                 'DIE-201', 'Dieta de 1500 kcal asignada a socio #112 Carlos Ruiz', '{"socioId":112,"dieta":"1500 kcal"}', DATEADD(day, -3, DATEADD(hour, 9, @hoy)), '/nutricion'),
('luis',     'pagos',        'REGISTRO',     'Factura',               'FAC-8801', 'Factura FAC-8801 emitida para socio #130 Sofía Ramírez por $1,200.00', '{"socioId":130,"monto":1200}', DATEADD(day, -3, DATEADD(hour, 11, @hoy)), '/pagos'),
('ana',      'socios',       'BAJA',         'Socio',                 'SOC-88', 'Baja de socio #88 Roberto Díaz solicitada por el socio', '{"socioId":88,"motivo":"Cambio de ciudad"}', DATEADD(day, -3, DATEADD(hour, 12, @hoy)), '/socios'),
('ana',      'entrenadores', 'ASIGNACION',   'Entrenador',            'ENT-03', 'Entrenador Bruno asignado a socio #131 Diego Hernández', '{"socioId":131,"entrenador":"Bruno"}', DATEADD(day, -3, DATEADD(hour, 13, @hoy)), '/entrenadores'),
('luis',     'rutinas',      'ALTA',         'Rutina',                'RUT-305', 'Rutina "Hipertrofia intermedia 3 días" creada', '{"nivel":"Intermedio","dias":3,"objetivo":"Hipertrofia"}', DATEADD(day, -3, DATEADD(hour, 18, @hoy)), '/rutinas'),

('ana',      'inicio',       'REGISTRO',     'Jornada',               'JOR-2026-01', 'Cierre de jornada registrado: 134 accesos, 12 pagos, 18 clases', '{"accesos":134,"pagos":12,"clases":18}', DATEADD(day, -3, DATEADD(hour, 19, @hoy)), '/inicio'),
('luis',     'pagos',        'REEMBOLSO',    'Pago',                  'PAG-1038', 'Reembolso de $425.00 registrado para socio #88 Roberto Díaz', '{"socioId":88,"monto":425}', DATEADD(day, -4, DATEADD(hour, 10, @hoy)), '/pagos'),
('ana',      'clases',       'INSCRIPCION',  'Reserva',               'RES-495', 'Inscripción de socio #104 María López a la clase Funcional 18:00', '{"socioId":104,"clase":"Funcional"}', DATEADD(day, -4, DATEADD(hour, 16, @hoy)), '/clases'),
('luis',     'entrenadores', 'ACTUALIZACION','Horario',               'HOR-02', 'Cambio de horario de la entrenadora Laura a turno matutino', '{"entrenador":"Laura","nuevoHorario":"06:00-14:00"}', DATEADD(day, -4, DATEADD(hour, 17, @hoy)), '/entrenadores'),
('ana',      'inventario',   'ALTA',         'Equipo',                'EQ-15', 'Alta de equipo EQ-15: bicicleta estática nueva', '{"equipoId":"EQ-15","tipo":"Bicicleta estática"}', DATEADD(day, -4, DATEADD(hour, 18, @hoy)), '/inventario'),

('luis',     'membresias',   'BAJA',         'Membresia',             'MEM-88', 'Cancelación de membresía Trimestral del socio #88 Roberto Díaz', '{"socioId":88,"plan":"Trimestral"}', DATEADD(day, -5, DATEADD(hour, 9, @hoy)), '/membresias'),
('ana',      'socios',       'ALTA',         'Socio',                 'SOC-129', 'Alta de socio #129 Valeria Ortiz con plan Premium', '{"socioId":129,"plan":"Premium"}', DATEADD(day, -5, DATEADD(hour, 10, @hoy)), '/socios'),
('luis',     'pagos',        'REGISTRO',     'Pago',                  'PAG-1036', 'Pago registrado de $1,200.00 para socio #129 Valeria Ortiz, plan Premium', '{"socioId":129,"monto":1200}', DATEADD(day, -5, DATEADD(hour, 17, @hoy)), '/pagos'),
('ana',      'asistencia',   'REGISTRO',     'IncidenciaAsistencia',  'INA-104', 'Falta marcada para socio #104 María López en clase de Spinning', '{"socioId":104,"clase":"Spinning","motivo":"Sin aviso"}', DATEADD(day, -5, DATEADD(hour, 18, @hoy)), '/asistencia'),
('luis',     'inventario',   'REGISTRO',     'IncidenciaEquipo',      'EQ-08', 'Falla reportada en elíptica #8: sensor de pulso intermitente', '{"equipoId":"EQ-08","severidad":"Baja"}', DATEADD(day, -5, DATEADD(hour, 19, @hoy)), '/inventario'),

('sandbox',  'inicio',       'REGISTRO',     'Jornada',               'JOR-2026-00', 'Configuración inicial del sistema verificada', '{"version":"1.0"}', DATEADD(day, -8, DATEADD(hour, 10, @hoy)), '/inicio'),
('luis',     'rutinas',      'ACTUALIZACION','Rutina',                'RUT-301', 'Rutina "Fuerza 3 días" actualizada con variante de sentadilla', '{"rutina":"Fuerza 3 días","ejercicio":"Sentadilla con barra"}', DATEADD(day, -9, DATEADD(hour, 11, @hoy)), '/rutinas');

PRINT 'Seed de bitácora insertado.';
GO

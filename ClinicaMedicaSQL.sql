
-- =====================================================================
-- PROYECTO: Sistema Clínica Médica (PostgreSQL)
-- Tablas: especialidades, medicos, medico_especialidad, pacientes, citas
-- =====================================================================
-- Antes de ejecutar: crear la base de datos y conectarse a ella.
--   CREATE DATABASE clinica_medica;

-- ---------------------------------------------------------------------
-- LIMPIEZA (permite ejecutar el script varias veces)
-- ---------------------------------------------------------------------
DROP TABLE IF EXISTS citas CASCADE;
DROP TABLE IF EXISTS medico_especialidad CASCADE;
DROP TABLE IF EXISTS pacientes CASCADE;
DROP TABLE IF EXISTS medicos CASCADE;
DROP TABLE IF EXISTS especialidades CASCADE;

-- ---------------------------------------------------------------------
-- CREACIÓN DE TABLAS
-- ---------------------------------------------------------------------

-- Especialidades médicas
CREATE TABLE especialidades (
    id_especialidad SERIAL PRIMARY KEY,
    nombre          VARCHAR(50)  NOT NULL UNIQUE,
    descripcion     VARCHAR(150) NOT NULL
);

-- Médicos de la clínica
CREATE TABLE medicos (
    id_medico       SERIAL PRIMARY KEY,
    exequatur       VARCHAR(10)  NOT NULL UNIQUE,          -- número de exequátur
    nombre          VARCHAR(50)  NOT NULL,
    apellido        VARCHAR(50)  NOT NULL,
    telefono        VARCHAR(12)  NOT NULL
                    CHECK (telefono ~ '^[0-9]{3}-[0-9]{3}-[0-9]{4}$'),
    email           VARCHAR(100) NOT NULL UNIQUE
                    CHECK (email LIKE '%@%'),
    tarifa_consulta NUMERIC(10,2) NOT NULL
                    CHECK (tarifa_consulta > 0)
);

-- Tabla intermedia: un médico puede tener varias especialidades
-- y una especialidad la tienen varios médicos (muchos a muchos)
CREATE TABLE medico_especialidad (
    id_medico          INT NOT NULL
                       REFERENCES medicos (id_medico) ON DELETE CASCADE,
    id_especialidad    INT NOT NULL
                       REFERENCES especialidades (id_especialidad),
    anio_certificacion INT NOT NULL
                       CHECK (anio_certificacion BETWEEN 1980 AND 2026),
    PRIMARY KEY (id_medico, id_especialidad)
);

-- Pacientes
CREATE TABLE pacientes (
    id_paciente      SERIAL PRIMARY KEY,
    cedula           VARCHAR(11) NOT NULL UNIQUE
                     CHECK (cedula ~ '^[0-9]{11}$'),
    nombre           VARCHAR(50) NOT NULL,
    apellido         VARCHAR(50) NOT NULL,
    fecha_nacimiento DATE        NOT NULL
                     CHECK (fecha_nacimiento >= DATE '1900-01-01'
                            AND fecha_nacimiento <= CURRENT_DATE),
    sexo             CHAR(1)     NOT NULL CHECK (sexo IN ('M', 'F')),
    telefono         VARCHAR(12) NOT NULL
                     CHECK (telefono ~ '^[0-9]{3}-[0-9]{3}-[0-9]{4}$'),
    ciudad           VARCHAR(50) NOT NULL,
    seguro           VARCHAR(40) NOT NULL DEFAULT 'Ninguno'
);

-- Citas médicas (relaciona pacientes y médicos)
CREATE TABLE citas (
    id_cita     SERIAL PRIMARY KEY,
    id_paciente INT NOT NULL REFERENCES pacientes (id_paciente),
    id_medico   INT NOT NULL REFERENCES medicos (id_medico),
    fecha_hora  TIMESTAMP    NOT NULL,
    motivo      VARCHAR(150) NOT NULL,
    estado      VARCHAR(15)  NOT NULL DEFAULT 'Programada'
                CHECK (estado IN ('Programada', 'Completada', 'Cancelada', 'No asistió')),
    costo       NUMERIC(10,2) NOT NULL CHECK (costo >= 0),
    UNIQUE (id_medico, fecha_hora)     -- un médico no puede tener dos citas a la misma hora
);

-- ---------------------------------------------------------------------
-- INSERCIÓN DE DATOS
-- ---------------------------------------------------------------------

-- 8 especialidades
INSERT INTO especialidades (nombre, descripcion) VALUES
('Medicina General', 'Atención primaria y chequeos generales'),
('Pediatría',        'Salud de niños y adolescentes'),
('Cardiología',      'Enfermedades del corazón y la circulación'),
('Dermatología',     'Enfermedades de la piel, el cabello y las uñas'),
('Ginecología',      'Salud del sistema reproductor femenino'),
('Traumatología',    'Lesiones de huesos, músculos y articulaciones'),
('Neurología',       'Enfermedades del sistema nervioso'),
('Oftalmología',     'Salud de los ojos y la visión');

-- 8 médicos
INSERT INTO medicos (exequatur, nombre, apellido, telefono, email, tarifa_consulta) VALUES
('EXQ-001', 'Carlos',  'Martínez',  '809-555-1001', 'carlos.martinez@clinica.com',  1500.00),
('EXQ-002', 'Laura',   'Peña',      '829-555-1002', 'laura.pena@clinica.com',       1800.00),
('EXQ-003', 'Roberto', 'Santana',   '849-555-1003', 'roberto.santana@clinica.com',  2500.00),
('EXQ-004', 'Ana',     'Rodríguez', '809-555-1004', 'ana.rodriguez@clinica.com',    2000.00),
('EXQ-005', 'Miguel',  'Fernández', '829-555-1005', 'miguel.fernandez@clinica.com', 2200.00),
('EXQ-006', 'Sofía',   'Herrera',   '849-555-1006', 'sofia.herrera@clinica.com',    2300.00),
('EXQ-007', 'Luis',    'Almonte',   '809-555-1007', 'luis.almonte@clinica.com',     3000.00),
('EXQ-008', 'Carmen',  'Báez',      '829-555-1008', 'carmen.baez@clinica.com',      1900.00);

-- 11 relaciones médico - especialidad (algunos médicos tienen dos)
INSERT INTO medico_especialidad (id_medico, id_especialidad, anio_certificacion) VALUES
(1, 1, 2008),
(1, 2, 2012),
(2, 2, 2010),
(2, 1, 2007),
(3, 3, 2005),
(3, 1, 2002),
(4, 4, 2011),
(5, 5, 2009),
(6, 6, 2013),
(7, 7, 2006),
(8, 8, 2014);

-- 10 pacientes
INSERT INTO pacientes (cedula, nombre, apellido, fecha_nacimiento, sexo, telefono, ciudad, seguro) VALUES
('00112345678', 'Juan',    'Pérez',    '1985-03-12', 'M', '809-555-0101', 'Santo Domingo Este',  'Senasa'),
('00223456789', 'María',   'Gómez',    '1990-07-25', 'F', '829-555-0102', 'Santiago',            'Humano'),
('00334567890', 'Pedro',   'Ramírez',  '1978-11-02', 'M', '849-555-0103', 'La Vega',             'Universal'),
('00445678901', 'Lucía',   'Díaz',     '2015-05-18', 'F', '809-555-0104', 'Santo Domingo Norte', 'Senasa'),
('00556789012', 'José',    'Castillo', '1962-01-30', 'M', '829-555-0105', 'San Cristóbal',       'Ninguno'),
('00667890123', 'Rosa',    'Medina',   '1995-09-09', 'F', '849-555-0106', 'Santo Domingo Este',  'Mapfre Salud'),
('00778901234', 'Andrés',  'Núñez',    '2008-12-21', 'M', '809-555-0107', 'Santiago',            'Humano'),
('00889012345', 'Elena',   'Vargas',   '1988-04-14', 'F', '829-555-0108', 'Puerto Plata',        'Universal'),
('00990123456', 'Manuel',  'Reyes',    '1971-06-05', 'M', '849-555-0109', 'San Pedro de Macorís', 'Senasa'),
('01001234567', 'Daniela', 'Cruz',     '2001-02-28', 'F', '809-555-0110', 'La Vega',             'Ninguno');

-- 13 citas
INSERT INTO citas (id_paciente, id_medico, fecha_hora, motivo, estado, costo) VALUES
(1, 1, '2026-11-03 09:00', 'Chequeo general',            'Completada', 1500.00),
(4, 2, '2026-11-04 10:30', 'Control de crecimiento',     'Completada', 1800.00),
(3, 3, '2026-11-05 08:00', 'Dolor en el pecho',          'Completada', 2500.00),
(2, 4, '2026-11-10 14:00', 'Revisión de un lunar',       'Completada', 2000.00),
(8, 5, '2026-11-12 11:00', 'Control ginecológico',       'Completada', 2200.00),
(5, 6, '2026-11-17 15:30', 'Dolor de rodilla',           'Cancelada',     0.00),
(6, 1, '2026-11-19 09:30', 'Gripe persistente',          'Completada', 1500.00),
(7, 2, '2026-11-24 16:00', 'Vacunación',                 'Completada', 1800.00),
(6, 1, '2026-11-26 09:00', 'Control de gripe',           'No asistió',    0.00),
(3, 3, '2026-12-08 08:30', 'Seguimiento cardiaco',       'Programada', 2500.00),
(9, 7, '2026-12-10 10:00', 'Dolores de cabeza',          'Programada', 3000.00),
(1, 4, '2026-12-12 13:00', 'Alergia en la piel',         'Programada', 2000.00),
(5, 6, '2026-12-15 15:00', 'Dolor de rodilla (reprogramada)', 'Programada', 2300.00);

-- ---------------------------------------------------------------------
-- CONSULTAS SELECT (13)
-- ---------------------------------------------------------------------

-- 1. Todos los pacientes ordenados por apellido (ORDER BY)
SELECT id_paciente, nombre, apellido, ciudad, seguro
FROM pacientes
ORDER BY apellido, nombre;

-- 2. Pacientes de Santo Domingo Este (WHERE)
SELECT nombre, apellido, telefono
FROM pacientes
WHERE ciudad = 'Santo Domingo Este';

-- 3. Médicos con tarifa mayor a RD$ 2,000, de mayor a menor (WHERE + ORDER BY)
SELECT nombre, apellido, tarifa_consulta
FROM medicos
WHERE tarifa_consulta > 2000
ORDER BY tarifa_consulta DESC;

-- 4. Citas con el nombre del paciente y del médico (INNER JOIN)
SELECT c.id_cita,
       c.fecha_hora,
       p.nombre || ' ' || p.apellido AS paciente,
       m.nombre || ' ' || m.apellido AS medico,
       c.estado
FROM citas c
INNER JOIN pacientes p ON p.id_paciente = c.id_paciente
INNER JOIN medicos   m ON m.id_medico   = c.id_medico
ORDER BY c.fecha_hora;

-- 5. Médicos y sus especialidades, usando la tabla intermedia (INNER JOIN)
SELECT m.nombre || ' ' || m.apellido AS medico,
       e.nombre                      AS especialidad,
       me.anio_certificacion
FROM medicos m
INNER JOIN medico_especialidad me ON me.id_medico = m.id_medico
INNER JOIN especialidades e       ON e.id_especialidad = me.id_especialidad
ORDER BY medico, especialidad;

-- 6. Médicos que no tienen citas (LEFT JOIN)
SELECT m.nombre, m.apellido
FROM medicos m
LEFT JOIN citas c ON c.id_medico = m.id_medico
WHERE c.id_cita IS NULL;

-- 7. Cantidad de citas por paciente, incluyendo los que no tienen (LEFT JOIN + GROUP BY)
SELECT p.nombre, p.apellido, COUNT(c.id_cita) AS total_citas
FROM pacientes p
LEFT JOIN citas c ON c.id_paciente = p.id_paciente
GROUP BY p.id_paciente, p.nombre, p.apellido
ORDER BY total_citas DESC, p.apellido;

-- 8. Cantidad de citas por estado (GROUP BY)
SELECT estado, COUNT(*) AS total
FROM citas
GROUP BY estado
ORDER BY total DESC;

-- 9. Médicos con 2 o más citas completadas (GROUP BY + HAVING)
SELECT m.nombre || ' ' || m.apellido AS medico,
       COUNT(*)                      AS citas_completadas
FROM medicos m
INNER JOIN citas c ON c.id_medico = m.id_medico
WHERE c.estado = 'Completada'
GROUP BY m.id_medico, m.nombre, m.apellido
HAVING COUNT(*) >= 2
ORDER BY citas_completadas DESC;

-- 10. Total facturado y promedio por médico, solo citas completadas (SUM y AVG)
SELECT m.nombre || ' ' || m.apellido AS medico,
       SUM(c.costo)                  AS total_facturado,
       ROUND(AVG(c.costo), 2)        AS promedio_por_cita
FROM medicos m
INNER JOIN citas c ON c.id_medico = m.id_medico
WHERE c.estado = 'Completada'
GROUP BY m.id_medico, m.nombre, m.apellido
ORDER BY total_facturado DESC;

-- 11. Citas con costo mayor al promedio de las completadas (subconsulta)
SELECT id_cita, motivo, costo
FROM citas
WHERE costo > (SELECT AVG(costo) FROM citas WHERE estado = 'Completada')
ORDER BY costo DESC;

-- 12. Pacientes atendidos por médicos de Pediatría (subconsulta con IN)
SELECT nombre, apellido
FROM pacientes
WHERE id_paciente IN (
    SELECT c.id_paciente
    FROM citas c
    INNER JOIN medico_especialidad me ON me.id_medico = c.id_medico
    INNER JOIN especialidades e       ON e.id_especialidad = me.id_especialidad
    WHERE e.nombre = 'Pediatría'
);

-- 13. Citas programadas a partir del 8 de diciembre de 2026 (WHERE con fechas)
SELECT c.fecha_hora, p.apellido AS paciente, c.motivo
FROM citas c
INNER JOIN pacientes p ON p.id_paciente = c.id_paciente
WHERE c.estado = 'Programada'
  AND c.fecha_hora >= TIMESTAMP '2026-12-08 00:00'
ORDER BY c.fecha_hora;

export interface ModuloNav {
  id: string;
  nombre: string;
  ruta: string;
  icono: string;
  descripcion: string;
  seccion: 'Operación diaria' | 'Servicios' | 'Recursos';
}

export const MODULOS: ModuloNav[] = [
  { id: 'inicio', nombre: 'Panel general', ruta: 'inicio', icono: '🏠', descripcion: 'Resumen operativo del gimnasio y cierre de jornada.', seccion: 'Operación diaria' },
  { id: 'socios', nombre: 'Socios', ruta: 'socios', icono: '👥', descripcion: 'Altas, actualizaciones de contacto y bajas de socios.', seccion: 'Operación diaria' },
  { id: 'membresias', nombre: 'Membresías', ruta: 'membresias', icono: '🎫', descripcion: 'Planes, renovaciones, cambios y cancelaciones.', seccion: 'Operación diaria' },
  { id: 'pagos', nombre: 'Pagos', ruta: 'pagos', icono: '💳', descripcion: 'Cobros, reembolsos y facturación.', seccion: 'Operación diaria' },
  { id: 'clases', nombre: 'Clases', ruta: 'clases', icono: '🧘', descripcion: 'Programación, reservas y cancelación de clases.', seccion: 'Servicios' },
  { id: 'entrenadores', nombre: 'Entrenadores', ruta: 'entrenadores', icono: '🏋️', descripcion: 'Asignaciones, horarios y evaluaciones físicas.', seccion: 'Servicios' },
  { id: 'asistencia', nombre: 'Asistencia', ruta: 'asistencia', icono: '✅', descripcion: 'Accesos del día y faltas o incidencias.', seccion: 'Servicios' },
  { id: 'rutinas', nombre: 'Rutinas', ruta: 'rutinas', icono: '📋', descripcion: 'Biblioteca y asignación de rutinas de ejercicio.', seccion: 'Servicios' },
  { id: 'nutricion', nombre: 'Nutrición', ruta: 'nutricion', icono: '🥗', descripcion: 'Planes nutricionales, dietas y mediciones.', seccion: 'Servicios' },
  { id: 'inventario', nombre: 'Inventario', ruta: 'inventario', icono: '🛠️', descripcion: 'Equipos, fallas y mantenimiento.', seccion: 'Recursos' },
];

export const MODULO_BITACORA: ModuloNav = {
  id: 'bitacora', nombre: 'Bitácora', ruta: 'bitacora', icono: '🗂️',
  descripcion: 'Auditoría de todas las acciones registradas por módulo y usuario.', seccion: 'Recursos',
};

export const MODULOS_TODOS: ModuloNav[] = [...MODULOS, MODULO_BITACORA];

export const NOMBRE_MODULO: Record<string, string> = Object.fromEntries(
  MODULOS_TODOS.map((m) => [m.id, m.nombre]),
);

export const OPERACIONES_BITACORA = [
  'ALTA', 'ACTUALIZACION', 'BAJA', 'REGISTRO', 'ASIGNACION', 'INSCRIPCION', 'REEMBOLSO',
];

export const ENTIDADES_BITACORA = [
  'Socio', 'Membresia', 'Pago', 'Factura', 'Clase', 'Reserva', 'Entrenador', 'Horario',
  'Evaluacion', 'Asistencia', 'IncidenciaAsistencia', 'Rutina', 'PlanNutricional', 'Dieta',
  'Antropometria', 'Equipo', 'IncidenciaEquipo', 'MantenimientoEquipo', 'Jornada',
];

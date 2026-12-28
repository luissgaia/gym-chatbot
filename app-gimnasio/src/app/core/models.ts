export interface ApiResponse<T> {
  result: number;
  mensaje?: string | null;
  data: T;
}

export interface RegistroBitacora {
  idBitacora: number;
  fecha: string;
  usuario: string;
  modulo: string;
  operacion: string;
  entidad: string;
  entidadId?: string | null;
  descripcion: string;
  detalle?: string | null;
  ruta?: string | null;
  archivado: boolean;
}

export interface PaginaBitacora {
  total: number;
  pagina: number;
  tamanoPagina: number;
  registros: RegistroBitacora[];
}

export interface FiltrosBitacora {
  usuario?: string | null;
  modulo?: string | null;
  operacion?: string | null;
  entidad?: string | null;
  entidadId?: string | null;
  busqueda?: string | null;
  desde?: string | null;
  hasta?: string | null;
  incluirArchivados?: boolean;
  pagina?: number;
  tamanoPagina?: number;
}

export interface AccionModuloPayload {
  usuario: string;
  accion: string;
  entidadId?: string | null;
  descripcion?: string | null;
  detalle?: Record<string, unknown> | null;
}

export interface MetaAsistente {
  modo?: string;
  modelo?: string | null;
  toolCalls?: number | null;
  latenciaMs?: number | null;
  recuperacion?: string | null;
  indiceVersion?: string | null;
  configVersion?: number;
}

export interface CitaDocumental {
  documentoId?: string | null;
  documento: string;
  version?: string | null;
  fuente?: string | null;
  seccion: string;
  pagina?: number | null;
  extracto: string;
}

export interface RespuestaAsistenteData {
  tipo: 'bitacora' | 'documental' | 'navegacion' | 'saludo' | 'ayuda' | string;
  mensaje: string;
  sugerencias?: string[];
  meta?: MetaAsistente;

  // Bitácora
  total?: number;
  truncado?: boolean;
  filtros?: Record<string, string | null>;
  registros?: RegistroBitacora[];
  porModulo?: Record<string, number>;
  porOperacion?: Record<string, number>;
  porUsuario?: Record<string, number>;

  // Documental
  disponible?: boolean;
  motivo?: string | null;
  citas?: CitaDocumental[];
  requiereAdvertenciaSalud?: boolean;

  // Navegación
  modulo?: string;
  moduloNombre?: string;
  ruta?: string;
  accionId?: string | null;
  accionEtiqueta?: string | null;
}

export interface SolicitudAsistente {
  mensaje: string;
  usuario?: string | null;
  modulo?: string | null;
  desde?: string | null;
  hasta?: string | null;
  contexto?: ContextoConversacion | null;
}

export interface ContextoConversacion {
  tipo?: string | null;
  modulo?: string | null;
  usuario?: string | null;
  entidad?: string | null;
  operacion?: string | null;
  documentoId?: string | null;
}

export interface CampoConfig {
  key: string;
  label: string;
  tipo: 'text' | 'number' | 'select' | 'textarea';
  placeholder?: string;
  requerido?: boolean;
  opciones?: { valor: string; etiqueta: string }[];
  valorInicial?: string;
}

export interface AccionConfig {
  accionId: string;
  etiqueta: string;
  descripcion?: string;
  entidadIdKey?: string;
  campos: CampoConfig[];
  construirDescripcion: (valores: Record<string, string>) => string;
}

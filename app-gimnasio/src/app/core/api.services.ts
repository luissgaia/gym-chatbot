import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import type {
  AccionModuloPayload, ApiResponse, FiltrosBitacora, PaginaBitacora,
  RegistroBitacora, RespuestaAsistenteData, SolicitudAsistente,
} from './models';

@Injectable({ providedIn: 'root' })
export class UsuarioService {
  readonly usuario = signal('');
}

@Injectable({ providedIn: 'root' })
export class BitacoraService {
  private readonly http = inject(HttpClient);
  private readonly api = environment.apiUrl;

  registrarAccion(modulo: string, payload: AccionModuloPayload): Observable<ApiResponse<RegistroBitacora>> {
    const headers = new HttpHeaders({ 'X-Usuario': payload.usuario });
    return this.http.post<ApiResponse<RegistroBitacora>>(
      `${this.api}modulos/${encodeURIComponent(modulo)}/acciones`, payload, { headers },
    );
  }

  listar(filtros: FiltrosBitacora): Observable<ApiResponse<PaginaBitacora>> {
    let params = new HttpParams();
    for (const [clave, valor] of Object.entries(filtros)) {
      if (valor !== null && valor !== undefined && valor !== '') {
        params = params.set(clave, String(valor));
      }
    }
    return this.http.get<ApiResponse<PaginaBitacora>>(`${this.api}bitacora`, { params });
  }

  detalle(id: number): Observable<ApiResponse<RegistroBitacora>> {
    return this.http.get<ApiResponse<RegistroBitacora>>(`${this.api}bitacora/${id}`);
  }

  usuarios(): Observable<ApiResponse<{ usuarios: string[] }>> {
    return this.http.get<ApiResponse<{ usuarios: string[] }>>(`${this.api}bitacora/usuarios`);
  }

  archivar(id: number): Observable<ApiResponse<null>> {
    return this.http.post<ApiResponse<null>>(`${this.api}bitacora/${id}/archivar`, {});
  }
}

@Injectable({ providedIn: 'root' })
export class AsistenteService {
  private readonly http = inject(HttpClient);
  private readonly api = environment.apiUrl;

  estado(): Observable<ApiResponse<{ habilitado: boolean }>> {
    return this.http.get<ApiResponse<{ habilitado: boolean }>>(`${this.api}asistente/estado`);
  }

  sugerencias(usuario?: string | null, modulo?: string | null): Observable<ApiResponse<string[]>> {
    let params = new HttpParams();
    if (usuario) params = params.set('usuario', usuario);
    if (modulo) params = params.set('modulo', modulo);
    return this.http.get<ApiResponse<string[]>>(`${this.api}asistente/sugerencias`, { params });
  }

  consultar(solicitud: SolicitudAsistente): Observable<ApiResponse<RespuestaAsistenteData>> {
    const headers = new HttpHeaders({ 'X-Usuario': solicitud.usuario ?? '' });
    return this.http.post<ApiResponse<RespuestaAsistenteData>>(
      `${this.api}asistente/consulta`, solicitud, { headers },
    );
  }
}

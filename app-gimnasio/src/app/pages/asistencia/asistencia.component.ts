import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { UsuarioService } from '../../core/api.services';
import type { AccionConfig } from '../../core/models';
import { AccionModuloComponent } from '../../shared/accion-modulo.component';

@Component({
  selector: 'app-asistencia',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AccionModuloComponent],
  template: `
    <div class="mx-auto max-w-7xl space-y-6">
      <header>
        <p class="text-xs font-semibold uppercase tracking-widest text-brand-600">Módulo</p>
        <h2 class="mt-1 text-2xl font-bold tracking-tight text-slate-900">Asistencia</h2>
        <p class="mt-1 max-w-2xl text-sm text-slate-500">Accesos del día y faltas de ejemplo. Registra un acceso o marca una falta para la bitácora.</p>
      </header>

      <section class="grid gap-4 sm:grid-cols-3">
        <article class="card card-pad">
          <p class="text-xs font-semibold uppercase tracking-wide text-slate-400">Accesos hoy</p>
          <p class="mt-2 text-3xl font-bold text-slate-900">134</p>
          <p class="mt-2 text-xs text-emerald-600">+6 vs ayer</p>
        </article>
        <article class="card card-pad">
          <p class="text-xs font-semibold uppercase tracking-wide text-slate-400">Hora pico</p>
          <p class="mt-2 text-3xl font-bold text-slate-900">19:00</p>
          <p class="mt-2 text-xs text-slate-500">32 accesos simultáneos</p>
        </article>
        <article class="card card-pad">
          <p class="text-xs font-semibold uppercase tracking-wide text-slate-400">Faltas registradas</p>
          <p class="mt-2 text-3xl font-bold text-slate-900">4</p>
          <p class="mt-2 text-xs text-amber-600">Clases con reserva</p>
        </article>
      </section>

      <div class="grid gap-6 xl:grid-cols-3">
        <section class="card xl:col-span-2">
          <div class="border-b border-slate-100 px-5 py-4">
            <h3 class="text-sm font-bold text-slate-900">Accesos recientes (ejemplo estático)</h3>
          </div>
          <div class="overflow-x-auto">
            <table class="table-base">
              <thead><tr><th>Folio</th><th>Socio</th><th>Hora</th><th>Método</th><th>Destino</th></tr></thead>
              <tbody>
                @for (a of accesos; track a.folio) {
                  <tr>
                    <td class="font-mono text-xs font-semibold text-slate-900">{{ a.folio }}</td>
                    <td class="font-medium text-slate-900">{{ a.socio }}</td>
                    <td>{{ a.hora }}</td>
                    <td class="text-slate-500">{{ a.metodo }}</td>
                    <td>{{ a.destino }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>

        <section class="card">
          <div class="border-b border-slate-100 px-5 py-4">
            <h3 class="text-sm font-bold text-slate-900">Acciones de asistencia</h3>
            <p class="text-xs text-slate-500">Accesos y faltas en bitácora.</p>
          </div>
          <div class="card-pad">
            <app-accion-modulo modulo="asistencia" [acciones]="acciones" [usuario]="usuario()" />
          </div>
        </section>
      </div>
    </div>
  `,
})
export class AsistenciaComponent {
  private readonly usuarioService = inject(UsuarioService);
  readonly usuario = this.usuarioService.usuario.asReadonly();

  readonly accesos = [
    { folio: 'AS-2001', socio: 'María López', hora: '08:10', metodo: 'QR', destino: 'Sala de fuerza' },
    { folio: 'AS-2002', socio: 'Carlos Ruiz', hora: '08:25', metodo: 'Huella', destino: 'Sala de fuerza' },
    { folio: 'AS-2003', socio: 'Sofía Ramírez', hora: '09:05', metodo: 'QR', destino: 'Spinning 09:00' },
    { folio: 'AS-2004', socio: 'Valeria Ortiz', hora: '09:20', metodo: 'QR', destino: 'Funcional' },
    { folio: 'AS-2005', socio: 'Diego Hernández', hora: '10:00', metodo: 'Huella', destino: 'Sala de fuerza' },
    { folio: 'AS-2006', socio: 'Fernanda Castro', hora: '10:15', metodo: 'QR', destino: 'Área cardio' },
  ];

  private readonly opcionesSocios = ['SOC-104 · María López', 'SOC-112 · Carlos Ruiz', 'SOC-129 · Valeria Ortiz', 'SOC-130 · Sofía Ramírez', 'SOC-131 · Diego Hernández'].map((s) => ({ valor: s, etiqueta: s }));
  private readonly opcionesClases = ['Spinning 09:00', 'Funcional 18:00', 'Yoga 07:00', 'Boxeo fitness 19:30'].map((c) => ({ valor: c, etiqueta: c }));

  readonly acciones: AccionConfig[] = [
    {
      accionId: 'registrar_acceso',
      etiqueta: 'Registrar acceso',
      campos: [
        { key: 'socio', label: 'Socio', tipo: 'select', opciones: this.opcionesSocios, requerido: true },
        { key: 'metodo', label: 'Método', tipo: 'select', opciones: ['QR', 'Huella', 'Tarjeta'].map((m) => ({ valor: m, etiqueta: m })), requerido: true },
        { key: 'destino', label: 'Destino', tipo: 'text', placeholder: 'Ej. Sala de fuerza', requerido: true },
      ],
      construirDescripcion: (v) => `Acceso registrado para ${v['socio']} por ${v['metodo']} hacia ${v['destino']}`,
    },
    {
      accionId: 'marcar_falta',
      etiqueta: 'Marcar falta',
      campos: [
        { key: 'socio', label: 'Socio', tipo: 'select', opciones: this.opcionesSocios, requerido: true },
        { key: 'clase', label: 'Clase', tipo: 'select', opciones: this.opcionesClases, requerido: true },
        { key: 'motivo', label: 'Motivo', tipo: 'text', placeholder: 'Ej. Sin aviso', requerido: true },
      ],
      construirDescripcion: (v) => `Falta marcada para ${v['socio']} en ${v['clase']} por: ${v['motivo']}`,
    },
  ];
}

import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { UsuarioService } from '../../core/api.services';
import type { AccionConfig } from '../../core/models';
import { AccionModuloComponent } from '../../shared/accion-modulo.component';

@Component({
  selector: 'app-inicio',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AccionModuloComponent, RouterLink],
  template: `
    <div class="mx-auto max-w-7xl space-y-6">
      <header class="flex flex-wrap items-end justify-between gap-4">
        <div>
          <p class="text-xs font-semibold uppercase tracking-widest text-brand-600">Panel general</p>
          <h2 class="mt-1 text-2xl font-bold tracking-tight text-slate-900">Hola, {{ usuario() }} 👋</h2>
          <p class="mt-1 max-w-2xl text-sm text-slate-500">Resumen operativo del gimnasio. Cada acción que registres en los módulos alimenta la bitácora y las respuestas del asistente.</p>
        </div>
        <div class="flex flex-wrap gap-2">
          <a [routerLink]="['/inicio', usuario(), 'pagos']" class="btn-secondary !py-2 !text-xs">💳 Ir a pagos</a>
          <a [routerLink]="['/inicio', usuario(), 'bitacora']" class="btn-primary !py-2 !text-xs">🗂️ Ver bitácora</a>
        </div>
      </header>

      <section class="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        @for (k of kpis; track k.titulo) {
          <article class="card card-pad">
            <div class="flex items-start justify-between gap-3">
              <div>
                <p class="text-xs font-semibold uppercase tracking-wide text-slate-400">{{ k.titulo }}</p>
                <p class="mt-2 text-3xl font-bold tracking-tight text-slate-900">{{ k.valor }}</p>
              </div>
              <span class="grid size-10 place-items-center rounded-2xl text-lg" [class]="k.fondo">{{ k.icono }}</span>
            </div>
            <p class="mt-3 text-xs" [class]="k.tendencia.startsWith('-') ? 'text-rose-600' : 'text-emerald-600'">{{ k.tendencia }}</p>
          </article>
        }
      </section>

      <div class="grid gap-6 xl:grid-cols-3">
        <section class="card xl:col-span-2">
          <div class="flex items-center justify-between border-b border-slate-100 px-5 py-4">
            <div>
              <h3 class="text-sm font-bold text-slate-900">Agenda de clases de hoy</h3>
              <p class="text-xs text-slate-500">Ocupación en tiempo real de la demo estática</p>
            </div>
            <a [routerLink]="['/inicio', usuario(), 'clases']" class="text-xs font-semibold text-brand-600 hover:underline">Ver clases</a>
          </div>
          <div class="overflow-x-auto">
            <table class="table-base">
              <thead><tr><th>Hora</th><th>Clase</th><th>Instructor</th><th>Lugares</th><th>Estado</th></tr></thead>
              <tbody>
                @for (c of agenda; track c.hora) {
                  <tr>
                    <td class="font-semibold text-slate-900">{{ c.hora }}</td>
                    <td>{{ c.clase }}</td>
                    <td class="text-slate-500">{{ c.instructor }}</td>
                    <td>{{ c.inscritos }}/{{ c.cupo }}</td>
                    <td><span class="badge" [class]="c.estado === 'Llena' ? 'bg-amber-100 text-amber-700' : 'bg-emerald-100 text-emerald-700'">{{ c.estado }}</span></td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>

        <section class="card">
          <div class="border-b border-slate-100 px-5 py-4">
            <h3 class="text-sm font-bold text-slate-900">Acciones del panel</h3>
            <p class="text-xs text-slate-500">Cierra la jornada y deja registro.</p>
          </div>
          <div class="card-pad">
            <app-accion-modulo modulo="inicio" [acciones]="acciones" [usuario]="usuario()" />
          </div>
        </section>
      </div>

      <div class="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        @for (m of accesos; track m.ruta) {
          <a [routerLink]="['/inicio', usuario(), m.ruta]" class="card flex items-center gap-3 p-4 transition hover:-translate-y-0.5 hover:border-brand-200 hover:shadow-md">
            <span class="grid size-11 place-items-center rounded-2xl bg-slate-100 text-xl">{{ m.icono }}</span>
            <div class="min-w-0">
              <p class="truncate text-sm font-semibold text-slate-900">{{ m.nombre }}</p>
              <p class="truncate text-xs text-slate-500">{{ m.detalle }}</p>
            </div>
          </a>
        }
      </div>
    </div>
  `,
})
export class InicioComponent {
  private readonly usuarioService = inject(UsuarioService);
  readonly usuario = this.usuarioService.usuario.asReadonly();

  readonly kpis = [
    { titulo: 'Socios activos', valor: '248', tendencia: '+12 este mes', icono: '👥', fondo: 'bg-blue-100 text-blue-700' },
    { titulo: 'Ingresos del mes', valor: '$182,450', tendencia: '+8.4% vs mes anterior', icono: '💳', fondo: 'bg-emerald-100 text-emerald-700' },
    { titulo: 'Clases hoy', valor: '18', tendencia: '4 con cupo disponible', icono: '🧘', fondo: 'bg-violet-100 text-violet-700' },
    { titulo: 'Asistencia hoy', valor: '134', tendencia: '+6 vs ayer', icono: '✅', fondo: 'bg-amber-100 text-amber-700' },
  ];

  readonly agenda = [
    { hora: '07:00', clase: 'Yoga matutino', instructor: 'Sofía', inscritos: 14, cupo: 15, estado: 'Disponible' },
    { hora: '09:00', clase: 'Spinning', instructor: 'Laura', inscritos: 20, cupo: 20, estado: 'Llena' },
    { hora: '12:30', clase: 'Funcional express', instructor: 'Bruno', inscritos: 11, cupo: 18, estado: 'Disponible' },
    { hora: '18:00', clase: 'Funcional', instructor: 'Bruno', inscritos: 16, cupo: 18, estado: 'Disponible' },
    { hora: '19:00', clase: 'Spinning', instructor: 'Laura', inscritos: 18, cupo: 20, estado: 'Disponible' },
  ];

  readonly accesos = [
    { nombre: 'Socios', detalle: 'Altas y contactos', ruta: 'socios', icono: '👥' },
    { nombre: 'Pagos', detalle: 'Cobros y facturas', ruta: 'pagos', icono: '💳' },
    { nombre: 'Nutrición', detalle: 'Dietas y mediciones', ruta: 'nutricion', icono: '🥗' },
    { nombre: 'Inventario', detalle: 'Equipos y fallas', ruta: 'inventario', icono: '🛠️' },
  ];

  readonly acciones: AccionConfig[] = [
    {
      accionId: 'registrar_jornada',
      etiqueta: 'Registrar cierre de jornada',
      campos: [
        { key: 'accesos', label: 'Accesos del día', tipo: 'number', valorInicial: '134', requerido: true },
        { key: 'pagos', label: 'Pagos registrados', tipo: 'number', valorInicial: '12', requerido: true },
        { key: 'clases', label: 'Clases impartidas', tipo: 'number', valorInicial: '18', requerido: true },
        { key: 'notas', label: 'Notas del cierre', tipo: 'textarea', placeholder: 'Incidencias, pendientes o comentarios…' },
      ],
      construirDescripcion: (v) => `Cierre de jornada registrado: ${v['accesos']} accesos, ${v['pagos']} pagos y ${v['clases']} clases.${v['notas'] ? ' Notas: ' + v['notas'] : ''}`,
    },
  ];
}

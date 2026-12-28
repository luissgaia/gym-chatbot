import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { UsuarioService } from '../../core/api.services';
import type { AccionConfig } from '../../core/models';
import { AccionModuloComponent } from '../../shared/accion-modulo.component';

@Component({
  selector: 'app-clases',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AccionModuloComponent],
  template: `
    <div class="mx-auto max-w-7xl space-y-6">
      <header>
        <p class="text-xs font-semibold uppercase tracking-widest text-brand-600">Módulo</p>
        <h2 class="mt-1 text-2xl font-bold tracking-tight text-slate-900">Clases</h2>
        <p class="mt-1 max-w-2xl text-sm text-slate-500">Programación semanal de ejemplo. Programa clases, inscribe socios o cancela una sesión.</p>
      </header>

      <div class="grid gap-6 xl:grid-cols-3">
        <section class="card xl:col-span-2">
          <div class="flex items-center justify-between border-b border-slate-100 px-5 py-4">
            <h3 class="text-sm font-bold text-slate-900">Horario de la semana</h3>
            <span class="text-xs text-slate-500">9 clases de ejemplo</span>
          </div>
          <div class="overflow-x-auto">
            <table class="table-base">
              <thead><tr><th>Clase</th><th>Día</th><th>Horario</th><th>Instructor</th><th>Cupo</th><th>Estado</th></tr></thead>
              <tbody>
                @for (c of clases; track c.id) {
                  <tr>
                    <td>
                      <p class="font-semibold text-slate-900">{{ c.nombre }}</p>
                      <p class="font-mono text-[11px] text-slate-400">{{ c.id }}</p>
                    </td>
                    <td>{{ c.dia }}</td>
                    <td class="font-semibold text-slate-900">{{ c.horario }}</td>
                    <td class="text-slate-500">{{ c.instructor }}</td>
                    <td>{{ c.inscritos }}/{{ c.cupo }}</td>
                    <td><span class="badge" [class]="c.estado === 'Programada' ? 'bg-emerald-100 text-emerald-700' : c.estado === 'Llena' ? 'bg-amber-100 text-amber-700' : 'bg-rose-100 text-rose-700'">{{ c.estado }}</span></td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>

        <section class="card">
          <div class="border-b border-slate-100 px-5 py-4">
            <h3 class="text-sm font-bold text-slate-900">Acciones de clases</h3>
            <p class="text-xs text-slate-500">Programación, reservas y cancelaciones.</p>
          </div>
          <div class="card-pad">
            <app-accion-modulo modulo="clases" [acciones]="acciones" [usuario]="usuario()" />
          </div>
        </section>
      </div>
    </div>
  `,
})
export class ClasesComponent {
  private readonly usuarioService = inject(UsuarioService);
  readonly usuario = this.usuarioService.usuario.asReadonly();

  readonly clases = [
    { id: 'CLA-22', nombre: 'Yoga', dia: 'Martes', horario: '07:00', instructor: 'Sofía', inscritos: 14, cupo: 15, estado: 'Programada' },
    { id: 'CLA-10', nombre: 'Spinning', dia: 'Lunes', horario: '09:00', instructor: 'Laura', inscritos: 20, cupo: 20, estado: 'Llena' },
    { id: 'CLA-11', nombre: 'Funcional express', dia: 'Lunes', horario: '12:30', instructor: 'Bruno', inscritos: 11, cupo: 18, estado: 'Programada' },
    { id: 'CLA-12', nombre: 'Funcional', dia: 'Lunes', horario: '18:00', instructor: 'Bruno', inscritos: 16, cupo: 18, estado: 'Programada' },
    { id: 'CLA-13', nombre: 'Spinning', dia: 'Lunes', horario: '19:00', instructor: 'Laura', inscritos: 18, cupo: 20, estado: 'Programada' },
    { id: 'CLA-14', nombre: 'Pilates', dia: 'Martes', horario: '18:00', instructor: 'Sofía', inscritos: 0, cupo: 15, estado: 'Cancelada' },
    { id: 'CLA-15', nombre: 'Boxeo fitness', dia: 'Miércoles', horario: '19:30', instructor: 'Bruno', inscritos: 12, cupo: 16, estado: 'Programada' },
    { id: 'CLA-16', nombre: 'Zumba', dia: 'Jueves', horario: '20:00', instructor: 'Laura', inscritos: 22, cupo: 25, estado: 'Programada' },
    { id: 'CLA-17', nombre: 'Movilidad', dia: 'Viernes', horario: '08:00', instructor: 'Sofía', inscritos: 9, cupo: 15, estado: 'Programada' },
  ];

  private readonly opcionesClases = this.clases.map((c) => ({ valor: c.id, etiqueta: `${c.nombre} · ${c.dia} ${c.horario}` }));
  private readonly opcionesSocios = ['SOC-104 · María López', 'SOC-112 · Carlos Ruiz', 'SOC-129 · Valeria Ortiz', 'SOC-130 · Sofía Ramírez', 'SOC-131 · Diego Hernández'].map((s) => ({ valor: s, etiqueta: s }));
  private readonly opcionesInstructores = ['Sofía', 'Laura', 'Bruno'].map((i) => ({ valor: i, etiqueta: i }));

  readonly acciones: AccionConfig[] = [
    {
      accionId: 'programar_clase',
      etiqueta: 'Programar clase',
      campos: [
        { key: 'nombre', label: 'Nombre de la clase', tipo: 'text', placeholder: 'Ej. Entrenamiento HIIT', requerido: true },
        { key: 'instructor', label: 'Instructor', tipo: 'select', opciones: this.opcionesInstructores, requerido: true },
        { key: 'horario', label: 'Día y horario', tipo: 'text', placeholder: 'Ej. Jueves 18:00', requerido: true },
        { key: 'cupo', label: 'Cupo', tipo: 'number', valorInicial: '15', requerido: true },
      ],
      construirDescripcion: (v) => `Clase ${v['nombre']} programada para ${v['horario']} con ${v['instructor']}, cupo ${v['cupo']}`,
    },
    {
      accionId: 'inscribir_clase',
      etiqueta: 'Inscribir socio',
      entidadIdKey: 'clase',
      campos: [
        { key: 'clase', label: 'Clase', tipo: 'select', opciones: this.opcionesClases, requerido: true },
        { key: 'socio', label: 'Socio', tipo: 'select', opciones: this.opcionesSocios, requerido: true },
      ],
      construirDescripcion: (v) => `Inscripción de ${v['socio']} a la clase ${v['clase']}`,
    },
    {
      accionId: 'cancelar_clase',
      etiqueta: 'Cancelar clase',
      entidadIdKey: 'clase',
      campos: [
        { key: 'clase', label: 'Clase', tipo: 'select', opciones: this.opcionesClases, requerido: true },
        { key: 'motivo', label: 'Motivo', tipo: 'text', placeholder: 'Ej. Baja asistencia', requerido: true },
      ],
      construirDescripcion: (v) => `Cancelación de la clase ${v['clase']} por: ${v['motivo']}`,
    },
  ];
}

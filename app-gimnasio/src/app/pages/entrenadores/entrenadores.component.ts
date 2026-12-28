import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { UsuarioService } from '../../core/api.services';
import type { AccionConfig } from '../../core/models';
import { AccionModuloComponent } from '../../shared/accion-modulo.component';

@Component({
  selector: 'app-entrenadores',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AccionModuloComponent],
  template: `
    <div class="mx-auto max-w-7xl space-y-6">
      <header>
        <p class="text-xs font-semibold uppercase tracking-widest text-brand-600">Módulo</p>
        <h2 class="mt-1 text-2xl font-bold tracking-tight text-slate-900">Entrenadores</h2>
        <p class="mt-1 max-w-2xl text-sm text-slate-500">Equipo de entrenadores y evaluaciones de ejemplo. Asigna entrenadores, ajusta horarios y registra evaluaciones físicas.</p>
      </header>

      <section class="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        @for (e of entrenadores; track e.id) {
          <article class="card card-pad">
            <div class="flex items-center gap-3">
              <span class="grid size-11 place-items-center rounded-2xl bg-brand-100 text-sm font-bold text-brand-700">{{ e.iniciales }}</span>
              <div class="min-w-0">
                <p class="truncate font-bold text-slate-900">{{ e.nombre }}</p>
                <p class="truncate text-xs text-slate-500">{{ e.especialidad }}</p>
              </div>
            </div>
            <p class="mt-3 text-xs text-slate-500">Horario: <span class="font-semibold text-slate-700">{{ e.horario }}</span></p>
            <p class="mt-1 text-xs text-slate-500">Socios asignados: <span class="font-semibold text-slate-700">{{ e.asignados }}</span></p>
          </article>
        }
      </section>

      <div class="grid gap-6 xl:grid-cols-3">
        <section class="card xl:col-span-2">
          <div class="border-b border-slate-100 px-5 py-4">
            <h3 class="text-sm font-bold text-slate-900">Evaluaciones físicas recientes (ejemplo)</h3>
          </div>
          <div class="overflow-x-auto">
            <table class="table-base">
              <thead><tr><th>Folio</th><th>Socio</th><th>Entrenador</th><th>Peso</th><th>Grasa</th><th>Fecha</th></tr></thead>
              <tbody>
                @for (ev of evaluaciones; track ev.folio) {
                  <tr>
                    <td class="font-mono text-xs font-semibold text-slate-900">{{ ev.folio }}</td>
                    <td class="font-medium text-slate-900">{{ ev.socio }}</td>
                    <td class="text-slate-500">{{ ev.entrenador }}</td>
                    <td>{{ ev.peso }}</td>
                    <td>{{ ev.grasa }}</td>
                    <td>{{ ev.fecha }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>

        <section class="card">
          <div class="border-b border-slate-100 px-5 py-4">
            <h3 class="text-sm font-bold text-slate-900">Acciones de entrenadores</h3>
            <p class="text-xs text-slate-500">Asignaciones, horarios y evaluaciones.</p>
          </div>
          <div class="card-pad">
            <app-accion-modulo modulo="entrenadores" [acciones]="acciones" [usuario]="usuario()" />
          </div>
        </section>
      </div>
    </div>
  `,
})
export class EntrenadoresComponent {
  private readonly usuarioService = inject(UsuarioService);
  readonly usuario = this.usuarioService.usuario.asReadonly();

  readonly entrenadores = [
    { id: 'ENT-01', nombre: 'Sofía Márquez', iniciales: 'SM', especialidad: 'Movilidad y yoga', horario: '06:00–14:00', asignados: 42 },
    { id: 'ENT-02', nombre: 'Laura Gómez', iniciales: 'LG', especialidad: 'Spinning y cardio', horario: '06:00–14:00', asignados: 58 },
    { id: 'ENT-03', nombre: 'Bruno Salas', iniciales: 'BS', especialidad: 'Fuerza e hipertrofia', horario: '12:00–20:00', asignados: 65 },
    { id: 'ENT-04', nombre: 'Andrea Ríos', iniciales: 'AR', especialidad: 'Rehabilitación y adulto mayor', horario: '08:00–16:00', asignados: 31 },
  ];

  readonly evaluaciones = [
    { folio: 'EVA-104', socio: 'María López', entrenador: 'Bruno Salas', peso: '68.4 kg', grasa: '24.1%', fecha: '27/12/2026' },
    { folio: 'EVA-112', socio: 'Carlos Ruiz', entrenador: 'Laura Gómez', peso: '82.5 kg', grasa: '18.2%', fecha: '24/12/2026' },
    { folio: 'EVA-129', socio: 'Valeria Ortiz', entrenador: 'Bruno Salas', peso: '61.0 kg', grasa: '22.0%', fecha: '23/12/2026' },
    { folio: 'EVA-130', socio: 'Sofía Ramírez', entrenador: 'Sofía Márquez', peso: '57.8 kg', grasa: '20.4%', fecha: '21/12/2026' },
  ];

  private readonly opcionesEntrenadores = this.entrenadores.map((e) => ({ valor: e.nombre, etiqueta: `${e.nombre} · ${e.especialidad}` }));
  private readonly opcionesSocios = ['SOC-104 · María López', 'SOC-112 · Carlos Ruiz', 'SOC-129 · Valeria Ortiz', 'SOC-130 · Sofía Ramírez', 'SOC-131 · Diego Hernández'].map((s) => ({ valor: s, etiqueta: s }));

  readonly acciones: AccionConfig[] = [
    {
      accionId: 'asignar_entrenador',
      etiqueta: 'Asignar entrenador',
      campos: [
        { key: 'entrenador', label: 'Entrenador', tipo: 'select', opciones: this.opcionesEntrenadores, requerido: true },
        { key: 'socio', label: 'Socio', tipo: 'select', opciones: this.opcionesSocios, requerido: true },
        { key: 'objetivo', label: 'Objetivo', tipo: 'text', placeholder: 'Ej. Ganar fuerza', requerido: true },
      ],
      construirDescripcion: (v) => `Entrenador ${v['entrenador']} asignado a ${v['socio']} para objetivo: ${v['objetivo']}`,
    },
    {
      accionId: 'cambiar_horario',
      etiqueta: 'Cambiar horario',
      entidadIdKey: 'entrenador',
      campos: [
        { key: 'entrenador', label: 'Entrenador', tipo: 'select', opciones: this.opcionesEntrenadores, requerido: true },
        { key: 'horario', label: 'Nuevo horario', tipo: 'text', placeholder: 'Ej. 08:00–16:00', requerido: true },
      ],
      construirDescripcion: (v) => `Cambio de horario de ${v['entrenador']} a ${v['horario']}`,
    },
    {
      accionId: 'registrar_evaluacion',
      etiqueta: 'Registrar evaluación',
      campos: [
        { key: 'socio', label: 'Socio', tipo: 'select', opciones: this.opcionesSocios, requerido: true },
        { key: 'entrenador', label: 'Entrenador', tipo: 'select', opciones: this.opcionesEntrenadores, requerido: true },
        { key: 'peso', label: 'Peso (kg)', tipo: 'number', placeholder: '68.4', requerido: true },
        { key: 'grasa', label: 'Grasa corporal (%)', tipo: 'number', placeholder: '24.1', requerido: true },
      ],
      construirDescripcion: (v) => `Evaluación física registrada para ${v['socio']} con ${v['entrenador']}: ${v['peso']} kg, ${v['grasa']}% grasa`,
    },
  ];
}

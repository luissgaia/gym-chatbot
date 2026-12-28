import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { UsuarioService } from '../../core/api.services';
import type { AccionConfig } from '../../core/models';
import { AccionModuloComponent } from '../../shared/accion-modulo.component';

@Component({
  selector: 'app-inventario',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AccionModuloComponent],
  template: `
    <div class="mx-auto max-w-7xl space-y-6">
      <header>
        <p class="text-xs font-semibold uppercase tracking-widest text-brand-600">Módulo</p>
        <h2 class="mt-1 text-2xl font-bold tracking-tight text-slate-900">Inventario</h2>
        <p class="mt-1 max-w-2xl text-sm text-slate-500">Equipos del gimnasio con datos estáticos. Registra equipo nuevo, reporta fallas o documenta mantenimiento.</p>
      </header>

      <section class="grid gap-4 sm:grid-cols-3">
        <article class="card card-pad">
          <p class="text-xs font-semibold uppercase tracking-wide text-slate-400">Equipos registrados</p>
          <p class="mt-2 text-3xl font-bold text-slate-900">86</p>
          <p class="mt-2 text-xs text-slate-500">12 áreas del gimnasio</p>
        </article>
        <article class="card card-pad">
          <p class="text-xs font-semibold uppercase tracking-wide text-slate-400">En mantenimiento</p>
          <p class="mt-2 text-3xl font-bold text-amber-600">2</p>
          <p class="mt-2 text-xs text-amber-600">Caminadora #12 · Elíptica #8</p>
        </article>
        <article class="card card-pad">
          <p class="text-xs font-semibold uppercase tracking-wide text-slate-400">Fallas abiertas</p>
          <p class="mt-2 text-3xl font-bold text-rose-600">1</p>
          <p class="mt-2 text-xs text-rose-600">Pendiente de refacción</p>
        </article>
      </section>

      <div class="grid gap-6 xl:grid-cols-3">
        <section class="card xl:col-span-2">
          <div class="flex items-center justify-between border-b border-slate-100 px-5 py-4">
            <h3 class="text-sm font-bold text-slate-900">Inventario de equipos (ejemplo)</h3>
            <span class="text-xs text-slate-500">8 equipos</span>
          </div>
          <div class="overflow-x-auto">
            <table class="table-base">
              <thead><tr><th>ID</th><th>Equipo</th><th>Tipo</th><th>Marca</th><th>Ubicación</th><th>Estado</th></tr></thead>
              <tbody>
                @for (e of equipos; track e.id) {
                  <tr>
                    <td class="font-mono text-xs font-semibold text-slate-900">{{ e.id }}</td>
                    <td class="font-medium text-slate-900">{{ e.nombre }}</td>
                    <td>{{ e.tipo }}</td>
                    <td class="text-slate-500">{{ e.marca }}</td>
                    <td>{{ e.ubicacion }}</td>
                    <td><span class="badge" [class]="e.estado === 'Operativo' ? 'bg-emerald-100 text-emerald-700' : e.estado === 'En mantenimiento' ? 'bg-amber-100 text-amber-700' : 'bg-rose-100 text-rose-700'">{{ e.estado }}</span></td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>

        <section class="card">
          <div class="border-b border-slate-100 px-5 py-4">
            <h3 class="text-sm font-bold text-slate-900">Acciones de inventario</h3>
            <p class="text-xs text-slate-500">Altas, fallas y mantenimiento.</p>
          </div>
          <div class="card-pad">
            <app-accion-modulo modulo="inventario" [acciones]="acciones" [usuario]="usuario()" />
          </div>
        </section>
      </div>
    </div>
  `,
})
export class InventarioComponent {
  private readonly usuarioService = inject(UsuarioService);
  readonly usuario = this.usuarioService.usuario.asReadonly();

  readonly equipos = [
    { id: 'EQ-12', nombre: 'Caminadora #12', tipo: 'Cardio', marca: 'Life Fitness', ubicacion: 'Área cardio', estado: 'En mantenimiento' },
    { id: 'EQ-15', nombre: 'Bicicleta estática #15', tipo: 'Cardio', marca: 'Spinning Pro', ubicacion: 'Salón de spinning', estado: 'Operativo' },
    { id: 'EQ-08', nombre: 'Elíptica #8', tipo: 'Cardio', marca: 'Octane', ubicacion: 'Área cardio', estado: 'Con falla' },
    { id: 'EQ-21', nombre: 'Prensa de piernas', tipo: 'Fuerza', marca: 'Hammer Strength', ubicacion: 'Sala de fuerza', estado: 'Operativo' },
    { id: 'EQ-22', nombre: 'Rack de sentadillas', tipo: 'Fuerza', marca: 'Rogue', ubicacion: 'Sala de fuerza', estado: 'Operativo' },
    { id: 'EQ-23', nombre: 'Banco plano', tipo: 'Fuerza', marca: 'Matrix', ubicacion: 'Sala de fuerza', estado: 'Operativo' },
    { id: 'EQ-30', nombre: 'Máquina de remo', tipo: 'Cardio', marca: 'Concept2', ubicacion: 'Área funcional', estado: 'Operativo' },
    { id: 'EQ-31', nombre: 'Set de mancuernas 5–30 kg', tipo: 'Peso libre', marca: 'Umax', ubicacion: 'Sala de fuerza', estado: 'Operativo' },
  ];

  private readonly opcionesEquipos = this.equipos.map((e) => ({ valor: e.id, etiqueta: `${e.id} · ${e.nombre}` }));

  readonly acciones: AccionConfig[] = [
    {
      accionId: 'registrar_equipo',
      etiqueta: 'Registrar equipo',
      campos: [
        { key: 'nombre', label: 'Nombre del equipo', tipo: 'text', placeholder: 'Ej. Bicicleta estática #16', requerido: true },
        { key: 'tipo', label: 'Tipo', tipo: 'select', opciones: ['Cardio', 'Fuerza', 'Peso libre', 'Funcional', 'Accesorio'].map((t) => ({ valor: t, etiqueta: t })), requerido: true },
        { key: 'marca', label: 'Marca', tipo: 'text', placeholder: 'Ej. Matrix' },
        { key: 'ubicacion', label: 'Ubicación', tipo: 'text', placeholder: 'Ej. Sala de fuerza', requerido: true },
      ],
      construirDescripcion: (v) => `Equipo registrado: ${v['nombre']} (${v['tipo']}${v['marca'] ? ', ' + v['marca'] : ''}) en ${v['ubicacion']}`,
    },
    {
      accionId: 'reportar_falla',
      etiqueta: 'Reportar falla',
      entidadIdKey: 'equipo',
      campos: [
        { key: 'equipo', label: 'Equipo', tipo: 'select', opciones: this.opcionesEquipos, requerido: true },
        { key: 'severidad', label: 'Severidad', tipo: 'select', opciones: ['Baja', 'Media', 'Alta'].map((s) => ({ valor: s, etiqueta: s })), requerido: true },
        { key: 'descripcion', label: 'Descripción de la falla', tipo: 'textarea', placeholder: 'Ej. Banda desgastada', requerido: true },
      ],
      construirDescripcion: (v) => `Falla reportada en ${v['equipo']} (severidad ${v['severidad']}): ${v['descripcion']}`,
    },
    {
      accionId: 'mantenimiento_equipo',
      etiqueta: 'Registrar mantenimiento',
      entidadIdKey: 'equipo',
      campos: [
        { key: 'equipo', label: 'Equipo', tipo: 'select', opciones: this.opcionesEquipos, requerido: true },
        { key: 'tipo', label: 'Tipo de mantenimiento', tipo: 'select', opciones: ['Preventivo', 'Correctivo', 'Cambio de refacción'].map((t) => ({ valor: t, etiqueta: t })), requerido: true },
        { key: 'notas', label: 'Notas', tipo: 'text', placeholder: 'Ej. Cambio de banda' },
      ],
      construirDescripcion: (v) => `Mantenimiento ${v['tipo'].toLowerCase()} registrado en ${v['equipo']}${v['notas'] ? ': ' + v['notas'] : ''}`,
    },
  ];
}

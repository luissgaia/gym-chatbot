import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { UsuarioService } from '../../core/api.services';
import type { AccionConfig } from '../../core/models';
import { AccionModuloComponent } from '../../shared/accion-modulo.component';

@Component({
  selector: 'app-rutinas',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AccionModuloComponent],
  template: `
    <div class="mx-auto max-w-7xl space-y-6">
      <header>
        <p class="text-xs font-semibold uppercase tracking-widest text-brand-600">Módulo</p>
        <h2 class="mt-1 text-2xl font-bold tracking-tight text-slate-900">Rutinas</h2>
        <p class="mt-1 max-w-2xl text-sm text-slate-500">Biblioteca de rutinas basada en la documentación de ejercicios del gimnasio. Crea, asigna o actualiza rutinas para los socios.</p>
      </header>

      <section class="grid gap-4 md:grid-cols-3">
        @for (r of biblioteca; track r.id) {
          <article class="card card-pad">
            <div class="flex items-start justify-between gap-2">
              <div>
                <h3 class="font-bold text-slate-900">{{ r.nombre }}</h3>
                <p class="mt-0.5 text-xs text-slate-500">{{ r.objetivo }}</p>
              </div>
              <span class="badge bg-violet-100 text-violet-700">{{ r.nivel }}</span>
            </div>
            <p class="mt-3 text-xs leading-relaxed text-slate-600">{{ r.ejercicios }}</p>
            <p class="mt-3 text-[11px] font-medium text-slate-400">Fuente: {{ r.fuente }}</p>
          </article>
        }
      </section>

      <div class="grid gap-6 xl:grid-cols-3">
        <section class="card xl:col-span-2">
          <div class="border-b border-slate-100 px-5 py-4">
            <h3 class="text-sm font-bold text-slate-900">Rutinas asignadas (ejemplo)</h3>
          </div>
          <div class="overflow-x-auto">
            <table class="table-base">
              <thead><tr><th>ID</th><th>Rutina</th><th>Socio</th><th>Días</th><th>Nivel</th><th>Estado</th></tr></thead>
              <tbody>
                @for (r of asignadas; track r.id) {
                  <tr>
                    <td class="font-mono text-xs font-semibold text-slate-900">{{ r.id }}</td>
                    <td class="font-medium text-slate-900">{{ r.rutina }}</td>
                    <td>{{ r.socio }}</td>
                    <td>{{ r.dias }}</td>
                    <td>{{ r.nivel }}</td>
                    <td><span class="badge" [class]="r.estado === 'Activa' ? 'bg-emerald-100 text-emerald-700' : 'bg-slate-100 text-slate-500'">{{ r.estado }}</span></td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>

        <section class="card">
          <div class="border-b border-slate-100 px-5 py-4">
            <h3 class="text-sm font-bold text-slate-900">Acciones de rutinas</h3>
            <p class="text-xs text-slate-500">Crear, asignar o actualizar.</p>
          </div>
          <div class="card-pad">
            <app-accion-modulo modulo="rutinas" [acciones]="acciones" [usuario]="usuario()" />
          </div>
        </section>
      </div>
    </div>
  `,
})
export class RutinasComponent {
  private readonly usuarioService = inject(UsuarioService);
  readonly usuario = this.usuarioService.usuario.asReadonly();

  readonly biblioteca = [
    { id: 'RUT-301', nombre: 'Fuerza 3 días', nivel: 'Intermedio', objetivo: 'Fuerza general', ejercicios: 'Sentadilla con barra, press de banca, remo con barra, peso muerto rumano y press militar.', fuente: 'Libro de intensidad media · Enciclopedia de ejercicios' },
    { id: 'RUT-305', nombre: 'Hipertrofia intermedia', nivel: 'Intermedio', objetivo: 'Hipertrofia muscular', ejercicios: 'Día 1 pecho/bíceps/abs · Día 2 espalda/tríceps/abs · Día 3 pierna/hombro/abs. 3 días, 4 semanas.', fuente: 'Entrenamiento de hipertrofia muscular' },
    { id: 'RUT-310', nombre: 'Movilidad y fuerza en casa', nivel: 'Principiante', objetivo: 'Acondicionamiento sin material', ejercicios: 'Sentadilla sobre pared, levantarse desde sentado, flexiones en cajón, estiramientos y circuitos con botellas.', fuente: '109 ejercicios sin gimnasio · Fammilia' },
  ];

  readonly asignadas = [
    { id: 'ASG-01', rutina: 'Fuerza 3 días', socio: 'Carlos Ruiz', dias: 'Lun · Mié · Vie', nivel: 'Intermedio', estado: 'Activa' },
    { id: 'ASG-02', rutina: 'Hipertrofia intermedia', socio: 'Diego Hernández', dias: 'Lun · Mié · Vie', nivel: 'Intermedio', estado: 'Activa' },
    { id: 'ASG-03', rutina: 'Movilidad y fuerza en casa', socio: 'María López', dias: 'Mar · Jue · Sáb', nivel: 'Principiante', estado: 'Activa' },
    { id: 'ASG-04', rutina: 'Fuerza 3 días', socio: 'Valeria Ortiz', dias: 'Lun · Jue', nivel: 'Intermedio', estado: 'Pausada' },
  ];

  private readonly opcionesRutinas = this.biblioteca.map((r) => ({ valor: r.nombre, etiqueta: `${r.nombre} · ${r.nivel}` }));
  private readonly opcionesSocios = ['SOC-104 · María López', 'SOC-112 · Carlos Ruiz', 'SOC-129 · Valeria Ortiz', 'SOC-130 · Sofía Ramírez', 'SOC-131 · Diego Hernández'].map((s) => ({ valor: s, etiqueta: s }));

  readonly acciones: AccionConfig[] = [
    {
      accionId: 'crear_rutina',
      etiqueta: 'Crear rutina',
      campos: [
        { key: 'nombre', label: 'Nombre de la rutina', tipo: 'text', placeholder: 'Ej. Fuerza 3 días', requerido: true },
        { key: 'nivel', label: 'Nivel', tipo: 'select', opciones: ['Principiante', 'Intermedio', 'Avanzado'].map((n) => ({ valor: n, etiqueta: n })), requerido: true },
        { key: 'objetivo', label: 'Objetivo', tipo: 'text', placeholder: 'Ej. Hipertrofia', requerido: true },
        { key: 'ejercicios', label: 'Ejercicios', tipo: 'textarea', placeholder: 'Sentadilla, press de banca, remo…', requerido: true },
      ],
      construirDescripcion: (v) => `Rutina «${v['nombre']}» creada (nivel ${v['nivel']}, objetivo ${v['objetivo']}): ${v['ejercicios']}`,
    },
    {
      accionId: 'asignar_rutina',
      etiqueta: 'Asignar rutina',
      entidadIdKey: 'socio',
      campos: [
        { key: 'rutina', label: 'Rutina', tipo: 'select', opciones: this.opcionesRutinas, requerido: true },
        { key: 'socio', label: 'Socio', tipo: 'select', opciones: this.opcionesSocios, requerido: true },
        { key: 'dias', label: 'Días por semana', tipo: 'number', valorInicial: '3', requerido: true },
      ],
      construirDescripcion: (v) => `Rutina «${v['rutina']}» asignada a ${v['socio']} (${v['dias']} días por semana)`,
    },
    {
      accionId: 'actualizar_rutina',
      etiqueta: 'Actualizar rutina',
      entidadIdKey: 'rutina',
      campos: [
        { key: 'rutina', label: 'Rutina', tipo: 'select', opciones: this.opcionesRutinas, requerido: true },
        { key: 'cambio', label: 'Cambio aplicado', tipo: 'text', placeholder: 'Ej. Agregar sentadilla búlgara', requerido: true },
      ],
      construirDescripcion: (v) => `Rutina «${v['rutina']}» actualizada: ${v['cambio']}`,
    },
  ];
}

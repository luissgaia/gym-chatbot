import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { UsuarioService } from '../../core/api.services';
import type { AccionConfig } from '../../core/models';
import { AccionModuloComponent } from '../../shared/accion-modulo.component';

@Component({
  selector: 'app-membresias',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AccionModuloComponent],
  template: `
    <div class="mx-auto max-w-7xl space-y-6">
      <header>
        <p class="text-xs font-semibold uppercase tracking-widest text-brand-600">Módulo</p>
        <h2 class="mt-1 text-2xl font-bold tracking-tight text-slate-900">Membresías</h2>
        <p class="mt-1 max-w-2xl text-sm text-slate-500">Planes del gimnasio y membresías de ejemplo. Renueva, cambia el plan o cancela una membresía.</p>
      </header>

      <section class="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        @for (p of planes; track p.nombre) {
          <article class="card card-pad">
            <div class="flex items-center justify-between">
              <h3 class="text-sm font-bold text-slate-900">{{ p.nombre }}</h3>
              <span class="badge" [class]="p.destacado ? 'bg-brand-100 text-brand-700' : 'bg-slate-100 text-slate-600'">{{ p.duracion }}</span>
            </div>
            <p class="mt-3 text-3xl font-bold tracking-tight text-slate-900">\${{ p.precio }}</p>
            <p class="mt-1 text-xs text-slate-400">por periodo</p>
            <ul class="mt-3 space-y-1.5 text-xs text-slate-600">
              @for (b of p.beneficios; track b) { <li>✓ {{ b }}</li> }
            </ul>
          </article>
        }
      </section>

      <div class="grid gap-6 xl:grid-cols-3">
        <section class="card xl:col-span-2">
          <div class="flex items-center justify-between border-b border-slate-100 px-5 py-4">
            <h3 class="text-sm font-bold text-slate-900">Membresías vigentes (ejemplo estático)</h3>
            <span class="text-xs text-slate-500">6 registros</span>
          </div>
          <div class="overflow-x-auto">
            <table class="table-base">
              <thead><tr><th>ID</th><th>Socio</th><th>Plan</th><th>Inicio</th><th>Vigencia</th><th>Estado</th></tr></thead>
              <tbody>
                @for (m of membresias; track m.id) {
                  <tr>
                    <td class="font-mono text-xs font-semibold text-slate-900">{{ m.id }}</td>
                    <td class="font-medium text-slate-900">{{ m.socio }}</td>
                    <td>{{ m.plan }}</td>
                    <td>{{ m.inicio }}</td>
                    <td>{{ m.fin }}</td>
                    <td><span class="badge" [class]="m.estado === 'Vigente' ? 'bg-emerald-100 text-emerald-700' : m.estado === 'Por vencer' ? 'bg-amber-100 text-amber-700' : 'bg-rose-100 text-rose-700'">{{ m.estado }}</span></td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>

        <section class="card">
          <div class="border-b border-slate-100 px-5 py-4">
            <h3 class="text-sm font-bold text-slate-900">Acciones de membresías</h3>
            <p class="text-xs text-slate-500">Se registran en la bitácora del módulo.</p>
          </div>
          <div class="card-pad">
            <app-accion-modulo modulo="membresias" [acciones]="acciones" [usuario]="usuario()" />
          </div>
        </section>
      </div>
    </div>
  `,
})
export class MembresiasComponent {
  private readonly usuarioService = inject(UsuarioService);
  readonly usuario = this.usuarioService.usuario.asReadonly();

  readonly planes = [
    { nombre: 'Básico', precio: '450', duracion: 'Mensual', destacado: false, beneficios: ['Acceso a sala de fuerza', 'Horario matutino'] },
    { nombre: 'Mensual', precio: '850', duracion: '30 días', destacado: true, beneficios: ['Acceso total', 'Clases grupales', 'Evaluación inicial'] },
    { nombre: 'Trimestral', precio: '2,250', duracion: '90 días', destacado: false, beneficios: ['Acceso total', '2 pausas de 1 semana'] },
    { nombre: 'Premium', precio: '1,200', duracion: 'Mensual', destacado: true, beneficios: ['Acceso total', 'Entrenador asignado', 'Plan nutricional'] },
  ];

  readonly membresias = [
    { id: 'MEM-104', socio: 'María López', plan: 'Mensual', inicio: '15/12/2026', fin: '15/01/2027', estado: 'Vigente' },
    { id: 'MEM-112', socio: 'Carlos Ruiz', plan: 'Mensual', inicio: '08/12/2026', fin: '08/01/2027', estado: 'Por vencer' },
    { id: 'MEM-129', socio: 'Valeria Ortiz', plan: 'Premium', inicio: '20/12/2026', fin: '20/01/2027', estado: 'Vigente' },
    { id: 'MEM-130', socio: 'Sofía Ramírez', plan: 'Premium', inicio: '10/11/2026', fin: '10/02/2027', estado: 'Vigente' },
    { id: 'MEM-131', socio: 'Diego Hernández', plan: 'Básico', inicio: '04/12/2026', fin: '04/01/2027', estado: 'Por vencer' },
    { id: 'MEM-088', socio: 'Roberto Díaz', plan: 'Trimestral', inicio: '01/10/2026', fin: '01/01/2027', estado: 'Cancelada' },
  ];

  private readonly opcionesMembresias = this.membresias.map((m) => ({ valor: m.id, etiqueta: `${m.id} · ${m.socio}` }));
  private readonly opcionesPlanes = this.planes.map((p) => ({ valor: p.nombre, etiqueta: `${p.nombre} · $${p.precio}` }));

  readonly acciones: AccionConfig[] = [
    {
      accionId: 'renovar_membresia',
      etiqueta: 'Renovar membresía',
      entidadIdKey: 'membresia',
      campos: [
        { key: 'membresia', label: 'Membresía', tipo: 'select', opciones: this.opcionesMembresias, requerido: true },
        { key: 'dias', label: 'Días de renovación', tipo: 'number', valorInicial: '30', requerido: true },
      ],
      construirDescripcion: (v) => `Renovación de membresía ${v['membresia']} por ${v['dias']} días`,
    },
    {
      accionId: 'cambiar_plan',
      etiqueta: 'Cambiar plan',
      entidadIdKey: 'membresia',
      campos: [
        { key: 'membresia', label: 'Membresía', tipo: 'select', opciones: this.opcionesMembresias, requerido: true },
        { key: 'plan', label: 'Nuevo plan', tipo: 'select', opciones: this.opcionesPlanes, requerido: true },
      ],
      construirDescripcion: (v) => `Cambio de plan de la membresía ${v['membresia']} a ${v['plan']}`,
    },
    {
      accionId: 'cancelar_membresia',
      etiqueta: 'Cancelar membresía',
      entidadIdKey: 'membresia',
      campos: [
        { key: 'membresia', label: 'Membresía', tipo: 'select', opciones: this.opcionesMembresias, requerido: true },
        { key: 'motivo', label: 'Motivo', tipo: 'text', placeholder: 'Ej. Solicitud del socio', requerido: true },
      ],
      construirDescripcion: (v) => `Cancelación de la membresía ${v['membresia']} por: ${v['motivo']}`,
    },
  ];
}

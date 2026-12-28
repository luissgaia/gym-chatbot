import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { UsuarioService } from '../../core/api.services';
import type { AccionConfig } from '../../core/models';
import { AccionModuloComponent } from '../../shared/accion-modulo.component';

@Component({
  selector: 'app-nutricion',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AccionModuloComponent],
  template: `
    <div class="mx-auto max-w-7xl space-y-6">
      <header>
        <p class="text-xs font-semibold uppercase tracking-widest text-brand-600">Módulo</p>
        <h2 class="mt-1 text-2xl font-bold tracking-tight text-slate-900">Nutrición</h2>
        <p class="mt-1 max-w-2xl text-sm text-slate-500">Planes alimenticios de la biblioteca del gimnasio y mediciones de ejemplo. Crea planes, asigna dietas y registra mediciones.</p>
      </header>

      <section class="grid gap-4 md:grid-cols-2 xl:grid-cols-4">
        @for (d of planes; track d.nombre) {
          <article class="card card-pad">
            <div class="flex items-start justify-between gap-2">
              <h3 class="text-sm font-bold text-slate-900">{{ d.nombre }}</h3>
              <span class="badge bg-emerald-100 text-emerald-700">{{ d.calorias }}</span>
            </div>
            <p class="mt-2 text-xs leading-relaxed text-slate-600">{{ d.descripcion }}</p>
            <p class="mt-3 text-[11px] font-medium text-slate-400">Fuente: {{ d.fuente }}</p>
          </article>
        }
      </section>

      <div class="grid gap-6 xl:grid-cols-3">
        <section class="card xl:col-span-2">
          <div class="border-b border-slate-100 px-5 py-4">
            <h3 class="text-sm font-bold text-slate-900">Dietas asignadas y mediciones (ejemplo)</h3>
          </div>
          <div class="overflow-x-auto">
            <table class="table-base">
              <thead><tr><th>Folio</th><th>Socio</th><th>Dieta / medición</th><th>Peso</th><th>Grasa</th><th>Fecha</th></tr></thead>
              <tbody>
                @for (m of seguimiento; track m.folio) {
                  <tr>
                    <td class="font-mono text-xs font-semibold text-slate-900">{{ m.folio }}</td>
                    <td class="font-medium text-slate-900">{{ m.socio }}</td>
                    <td>{{ m.detalle }}</td>
                    <td>{{ m.peso }}</td>
                    <td>{{ m.grasa }}</td>
                    <td>{{ m.fecha }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>

        <section class="card">
          <div class="border-b border-slate-100 px-5 py-4">
            <h3 class="text-sm font-bold text-slate-900">Acciones de nutrición</h3>
            <p class="text-xs text-slate-500">Planes, dietas y mediciones.</p>
          </div>
          <div class="card-pad">
            <app-accion-modulo modulo="nutricion" [acciones]="acciones" [usuario]="usuario()" />
          </div>
        </section>
      </div>
    </div>
  `,
})
export class NutricionComponent {
  private readonly usuarioService = inject(UsuarioService);
  readonly usuario = this.usuarioService.usuario.asReadonly();

  readonly planes = [
    { nombre: 'Dieta 1500 kcal', calorias: '1500 kcal', descripcion: 'Menú base con desayuno, media mañana, comida, merienda, cena y toma antes de acostarse.', fuente: 'Dieta de 1500 calorías' },
    { nombre: 'Dieta hipocalórica', calorias: '1000–1500 kcal', descripcion: 'Ejemplos abiertos por grupos de alimentos: verduras, farináceos, proteicos y frutas.', fuente: 'Dietas hipocalóricas' },
    { nombre: 'Menú semanal', calorias: '1800–2600 kcal', descripcion: 'Menú día a día de lunes a domingo con aporte diario de hidratos, grasas y proteínas.', fuente: 'Menú semanal fácil' },
    { nombre: 'Alimentación equilibrada', calorias: '1800–2200 kcal', descripcion: 'Recomendaciones dietéticas por situación fisiológica o patológica y raciones estándar.', fuente: 'Manual de Nutrición Kellogg\'s' },
  ];

  readonly seguimiento = [
    { folio: 'DIE-204', socio: 'María López', detalle: 'Dieta 1500 kcal', peso: '68.4 kg', grasa: '24.1%', fecha: '27/12/2026' },
    { folio: 'DIE-201', socio: 'Carlos Ruiz', detalle: 'Dieta 1500 kcal', peso: '82.5 kg', grasa: '18.2%', fecha: '25/12/2026' },
    { folio: 'DIE-205', socio: 'Sofía Ramírez', detalle: 'Menú semanal equilibrado', peso: '57.8 kg', grasa: '20.4%', fecha: '24/12/2026' },
    { folio: 'ANT-129', socio: 'Valeria Ortiz', detalle: 'Medición antropométrica', peso: '61.0 kg', grasa: '22.0%', fecha: '23/12/2026' },
  ];

  private readonly opcionesDietas = ['Dieta 1500 kcal', 'Dieta hipocalórica 1000 kcal', 'Menú semanal equilibrado', 'Alimentación equilibrada 1800 kcal'].map((d) => ({ valor: d, etiqueta: d }));
  private readonly opcionesSocios = ['SOC-104 · María López', 'SOC-112 · Carlos Ruiz', 'SOC-129 · Valeria Ortiz', 'SOC-130 · Sofía Ramírez', 'SOC-131 · Diego Hernández'].map((s) => ({ valor: s, etiqueta: s }));

  readonly acciones: AccionConfig[] = [
    {
      accionId: 'crear_plan',
      etiqueta: 'Crear plan nutricional',
      campos: [
        { key: 'nombre', label: 'Nombre del plan', tipo: 'text', placeholder: 'Ej. Menú semanal equilibrado', requerido: true },
        { key: 'calorias', label: 'Calorías diarias', tipo: 'number', placeholder: '1800', requerido: true },
        { key: 'objetivo', label: 'Objetivo', tipo: 'select', opciones: ['Descenso de peso', 'Mantenimiento', 'Ganancia muscular', 'Salud metabólica'].map((o) => ({ valor: o, etiqueta: o })), requerido: true },
      ],
      construirDescripcion: (v) => `Plan nutricional «${v['nombre']}» creado con ${v['calorias']} kcal para objetivo: ${v['objetivo']}`,
    },
    {
      accionId: 'asignar_dieta',
      etiqueta: 'Asignar dieta',
      entidadIdKey: 'socio',
      campos: [
        { key: 'dieta', label: 'Dieta', tipo: 'select', opciones: this.opcionesDietas, requerido: true },
        { key: 'socio', label: 'Socio', tipo: 'select', opciones: this.opcionesSocios, requerido: true },
        { key: 'notas', label: 'Notas', tipo: 'text', placeholder: 'Ej. Revisar en 4 semanas' },
      ],
      construirDescripcion: (v) => `Dieta «${v['dieta']}» asignada a ${v['socio']}${v['notas'] ? ': ' + v['notas'] : ''}`,
    },
    {
      accionId: 'registrar_medicion',
      etiqueta: 'Registrar medición',
      campos: [
        { key: 'socio', label: 'Socio', tipo: 'select', opciones: this.opcionesSocios, requerido: true },
        { key: 'peso', label: 'Peso (kg)', tipo: 'number', placeholder: '68.4', requerido: true },
        { key: 'grasa', label: 'Grasa corporal (%)', tipo: 'number', placeholder: '24.1', requerido: true },
        { key: 'cintura', label: 'Cintura (cm)', tipo: 'number', placeholder: '78' },
      ],
      construirDescripcion: (v) => `Medición antropométrica registrada para ${v['socio']}: ${v['peso']} kg, ${v['grasa']}% grasa${v['cintura'] ? ', cintura ' + v['cintura'] + ' cm' : ''}`,
    },
  ];
}

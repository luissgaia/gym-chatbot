import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { UsuarioService } from '../../core/api.services';
import type { AccionConfig } from '../../core/models';
import { AccionModuloComponent } from '../../shared/accion-modulo.component';

@Component({
  selector: 'app-socios',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AccionModuloComponent],
  template: `
    <div class="mx-auto max-w-7xl space-y-6">
      <header class="flex flex-wrap items-end justify-between gap-4">
        <div>
          <p class="text-xs font-semibold uppercase tracking-widest text-brand-600">Módulo</p>
          <h2 class="mt-1 text-2xl font-bold tracking-tight text-slate-900">Socios</h2>
          <p class="mt-1 max-w-2xl text-sm text-slate-500">Datos estáticos de ejemplo. Registra altas, cambios de contacto o bajas para que queden en la bitácora.</p>
        </div>
        <span class="badge bg-blue-100 text-blue-700">248 socios activos</span>
      </header>

      <div class="grid gap-6 xl:grid-cols-3">
        <section class="card xl:col-span-2">
          <div class="flex items-center justify-between border-b border-slate-100 px-5 py-4">
            <h3 class="text-sm font-bold text-slate-900">Directorio de socios</h3>
            <span class="text-xs text-slate-500">8 registros de ejemplo</span>
          </div>
          <div class="overflow-x-auto">
            <table class="table-base">
              <thead><tr><th>ID</th><th>Nombre</th><th>Plan</th><th>Entrenador</th><th>Vencimiento</th><th>Estado</th></tr></thead>
              <tbody>
                @for (s of socios; track s.id) {
                  <tr>
                    <td class="font-mono text-xs font-semibold text-slate-900">{{ s.id }}</td>
                    <td>
                      <p class="font-semibold text-slate-900">{{ s.nombre }}</p>
                      <p class="text-xs text-slate-400">{{ s.telefono }}</p>
                    </td>
                    <td>{{ s.plan }}</td>
                    <td class="text-slate-500">{{ s.entrenador }}</td>
                    <td>{{ s.vencimiento }}</td>
                    <td><span class="badge" [class]="s.estado === 'Activo' ? 'bg-emerald-100 text-emerald-700' : s.estado === 'Suspendido' ? 'bg-amber-100 text-amber-700' : 'bg-slate-100 text-slate-500'">{{ s.estado }}</span></td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>

        <section class="card">
          <div class="border-b border-slate-100 px-5 py-4">
            <h3 class="text-sm font-bold text-slate-900">Acciones de socios</h3>
            <p class="text-xs text-slate-500">Cada acción inserta un registro en bitácora.</p>
          </div>
          <div class="card-pad">
            <app-accion-modulo modulo="socios" [acciones]="acciones" [usuario]="usuario()" />
          </div>
        </section>
      </div>
    </div>
  `,
})
export class SociosComponent {
  private readonly usuarioService = inject(UsuarioService);
  readonly usuario = this.usuarioService.usuario.asReadonly();

  readonly socios = [
    { id: 'SOC-104', nombre: 'María López', telefono: '477-555-0104', plan: 'Mensual', entrenador: 'Bruno', vencimiento: '15/01/2027', estado: 'Activo' },
    { id: 'SOC-112', nombre: 'Carlos Ruiz', telefono: '477-555-0112', plan: 'Mensual', entrenador: 'Laura', vencimiento: '08/01/2027', estado: 'Activo' },
    { id: 'SOC-129', nombre: 'Valeria Ortiz', telefono: '477-555-0129', plan: 'Premium', entrenador: 'Bruno', vencimiento: '20/03/2027', estado: 'Activo' },
    { id: 'SOC-130', nombre: 'Sofía Ramírez', telefono: '477-555-0130', plan: 'Premium', entrenador: 'Sofía', vencimiento: '10/02/2027', estado: 'Activo' },
    { id: 'SOC-131', nombre: 'Diego Hernández', telefono: '477-555-0131', plan: 'Básico', entrenador: 'Bruno', vencimiento: '04/01/2027', estado: 'Activo' },
    { id: 'SOC-088', nombre: 'Roberto Díaz', telefono: '477-555-0088', plan: 'Trimestral', entrenador: 'Sin asignar', vencimiento: '01/01/2027', estado: 'Baja' },
    { id: 'SOC-140', nombre: 'Fernanda Castro', telefono: '477-555-0140', plan: 'Mensual', entrenador: 'Laura', vencimiento: '18/01/2027', estado: 'Activo' },
    { id: 'SOC-141', nombre: 'Jorge Navarro', telefono: '477-555-0141', plan: 'Básico', entrenador: 'Sin asignar', vencimiento: '22/12/2026', estado: 'Suspendido' },
  ];

  private readonly opcionesSocios = this.socios.map((s) => ({ valor: s.id, etiqueta: `${s.id} · ${s.nombre}` }));

  readonly acciones: AccionConfig[] = [
    {
      accionId: 'alta_socio',
      etiqueta: 'Alta de socio',
      campos: [
        { key: 'nombre', label: 'Nombre completo', tipo: 'text', placeholder: 'Ej. Lucía Mendoza', requerido: true },
        { key: 'plan', label: 'Plan', tipo: 'select', opciones: ['Básico', 'Mensual', 'Trimestral', 'Premium'].map((p) => ({ valor: p, etiqueta: p })), requerido: true },
        { key: 'telefono', label: 'Teléfono', tipo: 'text', placeholder: '477-555-0000' },
      ],
      construirDescripcion: (v) => `Alta de socio ${v['nombre']} con plan ${v['plan']}${v['telefono'] ? ', tel. ' + v['telefono'] : ''}`,
    },
    {
      accionId: 'actualizar_contacto',
      etiqueta: 'Actualizar contacto',
      entidadIdKey: 'socio',
      campos: [
        { key: 'socio', label: 'Socio', tipo: 'select', opciones: this.opcionesSocios, requerido: true },
        { key: 'telefono', label: 'Nuevo teléfono', tipo: 'text', placeholder: '477-555-0199' },
        { key: 'correo', label: 'Correo electrónico', tipo: 'text', placeholder: 'socio@correo.com' },
      ],
      construirDescripcion: (v) => `Actualización de contacto del socio ${v['socio']}${v['telefono'] ? ': tel. ' + v['telefono'] : ''}${v['correo'] ? ', correo ' + v['correo'] : ''}`,
    },
    {
      accionId: 'baja_socio',
      etiqueta: 'Baja de socio',
      entidadIdKey: 'socio',
      campos: [
        { key: 'socio', label: 'Socio', tipo: 'select', opciones: this.opcionesSocios, requerido: true },
        { key: 'motivo', label: 'Motivo', tipo: 'select', opciones: ['Solicitud del socio', 'Cambio de ciudad', 'Falta de pago', 'Otro'].map((m) => ({ valor: m, etiqueta: m })), requerido: true },
      ],
      construirDescripcion: (v) => `Baja del socio ${v['socio']} por motivo: ${v['motivo']}`,
    },
  ];
}

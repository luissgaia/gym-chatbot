import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { UsuarioService } from '../../core/api.services';
import type { AccionConfig } from '../../core/models';
import { AccionModuloComponent } from '../../shared/accion-modulo.component';

@Component({
  selector: 'app-pagos',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AccionModuloComponent],
  template: `
    <div class="mx-auto max-w-7xl space-y-6">
      <header>
        <p class="text-xs font-semibold uppercase tracking-widest text-brand-600">Módulo</p>
        <h2 class="mt-1 text-2xl font-bold tracking-tight text-slate-900">Pagos</h2>
        <p class="mt-1 max-w-2xl text-sm text-slate-500">Caja del gimnasio con datos de ejemplo. Registra cobros, reembolsos y facturas para que el asistente pueda responder por ellos.</p>
      </header>

      <section class="grid gap-4 sm:grid-cols-3">
        <article class="card card-pad">
          <p class="text-xs font-semibold uppercase tracking-wide text-slate-400">Ingresos de hoy</p>
          <p class="mt-2 text-3xl font-bold text-slate-900">$4,850</p>
          <p class="mt-2 text-xs text-emerald-600">6 pagos registrados</p>
        </article>
        <article class="card card-pad">
          <p class="text-xs font-semibold uppercase tracking-wide text-slate-400">Ingresos del mes</p>
          <p class="mt-2 text-3xl font-bold text-slate-900">$182,450</p>
          <p class="mt-2 text-xs text-emerald-600">+8.4% contra noviembre</p>
        </article>
        <article class="card card-pad">
          <p class="text-xs font-semibold uppercase tracking-wide text-slate-400">Pendientes de cobro</p>
          <p class="mt-2 text-3xl font-bold text-slate-900">$6,300</p>
          <p class="mt-2 text-xs text-amber-600">7 membresías por vencer</p>
        </article>
      </section>

      <div class="grid gap-6 xl:grid-cols-3">
        <section class="card xl:col-span-2">
          <div class="flex items-center justify-between border-b border-slate-100 px-5 py-4">
            <h3 class="text-sm font-bold text-slate-900">Movimientos recientes (estático)</h3>
            <span class="text-xs text-slate-500">8 registros</span>
          </div>
          <div class="overflow-x-auto">
            <table class="table-base">
              <thead><tr><th>Folio</th><th>Socio</th><th>Concepto</th><th>Método</th><th>Monto</th><th>Estado</th></tr></thead>
              <tbody>
                @for (p of pagos; track p.folio) {
                  <tr>
                    <td class="font-mono text-xs font-semibold text-slate-900">{{ p.folio }}</td>
                    <td class="font-medium text-slate-900">{{ p.socio }}</td>
                    <td>{{ p.concepto }}</td>
                    <td class="text-slate-500">{{ p.metodo }}</td>
                    <td class="font-semibold text-slate-900">{{ p.monto }}</td>
                    <td><span class="badge" [class]="p.estado === 'Pagado' ? 'bg-emerald-100 text-emerald-700' : 'bg-orange-100 text-orange-700'">{{ p.estado }}</span></td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        </section>

        <section class="card">
          <div class="border-b border-slate-100 px-5 py-4">
            <h3 class="text-sm font-bold text-slate-900">Acciones de pagos</h3>
            <p class="text-xs text-slate-500">Cada cobro o factura queda auditado.</p>
          </div>
          <div class="card-pad">
            <app-accion-modulo modulo="pagos" [acciones]="acciones" [usuario]="usuario()" />
          </div>
        </section>
      </div>
    </div>
  `,
})
export class PagosComponent {
  private readonly usuarioService = inject(UsuarioService);
  readonly usuario = this.usuarioService.usuario.asReadonly();

  readonly pagos = [
    { folio: 'PAG-1045', socio: 'María López', concepto: 'Mensualidad', metodo: 'Tarjeta', monto: '$850.00', estado: 'Pagado' },
    { folio: 'PAG-1044', socio: 'Carlos Ruiz', concepto: 'Mensualidad', metodo: 'Efectivo', monto: '$850.00', estado: 'Pagado' },
    { folio: 'PAG-1038', socio: 'Roberto Díaz', concepto: 'Reembolso', metodo: 'Transferencia', monto: '$425.00', estado: 'Reembolsado' },
    { folio: 'PAG-1036', socio: 'Valeria Ortiz', concepto: 'Plan Premium', metodo: 'Tarjeta', monto: '$1,200.00', estado: 'Pagado' },
    { folio: 'PAG-1035', socio: 'Sofía Ramírez', concepto: 'Plan Premium', metodo: 'Transferencia', monto: '$1,200.00', estado: 'Pagado' },
    { folio: 'PAG-1034', socio: 'Diego Hernández', concepto: 'Plan Básico', metodo: 'Efectivo', monto: '$450.00', estado: 'Pagado' },
    { folio: 'FAC-8801', socio: 'Sofía Ramírez', concepto: 'Factura Plan Premium', metodo: 'Transferencia', monto: '$1,200.00', estado: 'Pagado' },
    { folio: 'PAG-1033', socio: 'Jorge Navarro', concepto: 'Inscripción', metodo: 'Tarjeta', monto: '$300.00', estado: 'Pagado' },
  ];

  private readonly opcionesPagos = this.pagos.map((p) => ({ valor: p.folio, etiqueta: `${p.folio} · ${p.socio} · ${p.monto}` }));
  private readonly opcionesSocios = Array.from(new Set(this.pagos.map((p) => p.socio))).map((s) => ({ valor: s, etiqueta: s }));

  readonly acciones: AccionConfig[] = [
    {
      accionId: 'registrar_pago',
      etiqueta: 'Registrar pago',
      campos: [
        { key: 'socio', label: 'Socio', tipo: 'select', opciones: this.opcionesSocios, requerido: true },
        { key: 'concepto', label: 'Concepto', tipo: 'select', opciones: ['Mensualidad', 'Plan Premium', 'Plan Básico', 'Inscripción', 'Clase extra'].map((c) => ({ valor: c, etiqueta: c })), requerido: true },
        { key: 'monto', label: 'Monto (MXN)', tipo: 'number', placeholder: '850', requerido: true },
        { key: 'metodo', label: 'Método', tipo: 'select', opciones: ['Efectivo', 'Tarjeta', 'Transferencia'].map((m) => ({ valor: m, etiqueta: m })), requerido: true },
      ],
      construirDescripcion: (v) => `Pago registrado de $${v['monto']} para ${v['socio']} por concepto ${v['concepto']} (${v['metodo']})`,
    },
    {
      accionId: 'reembolsar_pago',
      etiqueta: 'Reembolsar pago',
      entidadIdKey: 'folio',
      campos: [
        { key: 'folio', label: 'Pago', tipo: 'select', opciones: this.opcionesPagos, requerido: true },
        { key: 'monto', label: 'Monto a reembolsar', tipo: 'number', placeholder: '425', requerido: true },
        { key: 'motivo', label: 'Motivo', tipo: 'text', placeholder: 'Ej. Baja de socio', requerido: true },
      ],
      construirDescripcion: (v) => `Reembolso de $${v['monto']} registrado para el pago ${v['folio']} por: ${v['motivo']}`,
    },
    {
      accionId: 'emitir_factura',
      etiqueta: 'Emitir factura',
      entidadIdKey: 'pago',
      campos: [
        { key: 'pago', label: 'Pago', tipo: 'select', opciones: this.opcionesPagos, requerido: true },
        { key: 'rfc', label: 'RFC del socio', tipo: 'text', placeholder: 'XAXX010101000', requerido: true },
      ],
      construirDescripcion: (v) => `Factura emitida para el pago ${v['pago']} con RFC ${v['rfc']}`,
    },
  ];
}

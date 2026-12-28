import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { BitacoraService } from '../core/api.services';
import type { AccionConfig, RegistroBitacora } from '../core/models';

@Component({
  selector: 'app-accion-modulo',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="space-y-4">
      <div class="flex flex-wrap gap-2">
        @for (accion of acciones(); track accion.accionId; let i = $index) {
          <button
            type="button"
            class="rounded-xl px-3 py-2 text-xs font-semibold transition"
            [class]="i === indiceAccion()
              ? 'bg-brand-600 text-white shadow-sm'
              : 'border border-slate-200 bg-slate-50 text-slate-600 hover:border-brand-200 hover:bg-brand-50 hover:text-brand-700'"
            (click)="seleccionar(i)"
          >
            {{ accion.etiqueta }}
          </button>
        }
      </div>

      @if (accionActual(); as accion) {
        <form class="space-y-3" (submit)="$event.preventDefault(); enviar()">
          @for (campo of accion.campos; track campo.key) {
            <label class="block">
              <span class="field-label">{{ campo.label }} @if (campo.requerido) { <span class="text-rose-500">*</span> }</span>
              @switch (campo.tipo) {
                @case ('select') {
                  <select class="field-input" [value]="valor(campo.key)" (change)="set(campo.key, $event)">
                    <option value="">Selecciona una opción…</option>
                    @for (opcion of campo.opciones ?? []; track opcion.valor) {
                      <option [value]="opcion.valor">{{ opcion.etiqueta }}</option>
                    }
                  </select>
                }
                @case ('textarea') {
                  <textarea class="field-input min-h-20 resize-y" [placeholder]="campo.placeholder ?? ''"
                    [value]="valor(campo.key)" (input)="set(campo.key, $event)"></textarea>
                }
                @default {
                  <input class="field-input" [type]="campo.tipo === 'number' ? 'number' : 'text'"
                    [placeholder]="campo.placeholder ?? ''" [value]="valor(campo.key)"
                    (input)="set(campo.key, $event)" />
                }
              }
            </label>
          }

          @if (error()) {
            <div class="rounded-xl border border-rose-200 bg-rose-50 px-3 py-2.5 text-xs font-medium text-rose-700">{{ error() }}</div>
          }
          @if (ultimoRegistro(); as registro) {
            <div class="rounded-xl border border-emerald-200 bg-emerald-50 px-3 py-2.5 text-xs text-emerald-800">
              <p class="font-semibold">Registrado en bitácora #{{ registro.idBitacora }}</p>
              <p class="mt-0.5 text-emerald-700">{{ registro.descripcion }}</p>
            </div>
          }

          <button class="btn-primary w-full" type="submit" [disabled]="enviando()">
            @if (enviando()) { <span class="size-4 animate-spin rounded-full border-2 border-white/40 border-t-white"></span> }
            {{ enviando() ? 'Registrando…' : accion.etiqueta }}
          </button>
          <p class="text-[11px] leading-relaxed text-slate-400">
            Cada acción queda en la bitácora con el usuario <strong class="font-semibold text-slate-500">{{ usuario() }}</strong> y puede consultarse por el asistente.
          </p>
        </form>
      }
    </div>
  `,
})
export class AccionModuloComponent {
  private readonly bitacora = inject(BitacoraService);

  readonly modulo = input.required<string>();
  readonly acciones = input.required<AccionConfig[]>();
  readonly usuario = input.required<string>();

  readonly indiceAccion = signal(0);
  readonly valores = signal<Record<string, string>>({});
  readonly enviando = signal(false);
  readonly error = signal<string | null>(null);
  readonly ultimoRegistro = signal<RegistroBitacora | null>(null);

  readonly accionActual = computed<AccionConfig | undefined>(() => this.acciones()[this.indiceAccion()]);

  readonly valoresActuales = computed<Record<string, string>>(() => {
    const base: Record<string, string> = {};
    for (const campo of this.accionActual()?.campos ?? []) {
      base[campo.key] = campo.valorInicial ?? '';
    }
    return { ...base, ...this.valores() };
  });

  seleccionar(indice: number): void {
    this.indiceAccion.set(indice);
    this.error.set(null);
    this.ultimoRegistro.set(null);
    this.valores.set({});
  }

  valor(key: string): string {
    return this.valoresActuales()[key] ?? '';
  }

  set(key: string, evento: Event): void {
    const target = evento.target as HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement;
    this.valores.update((actual) => ({ ...actual, [key]: target.value }));
  }

  enviar(): void {
    const accion = this.accionActual();
    if (!accion || this.enviando()) return;
    const valores = this.valoresActuales();
    const faltante = accion.campos.find((c) => c.requerido && !String(valores[c.key] ?? '').trim());
    if (faltante) {
      this.error.set(`Completa el campo «${faltante.label}».`);
      return;
    }
    this.enviando.set(true);
    this.error.set(null);
    this.ultimoRegistro.set(null);
    const entidadId = accion.entidadIdKey ? (valores[accion.entidadIdKey] || null) : null;
    this.bitacora.registrarAccion(this.modulo(), {
      usuario: this.usuario(),
      accion: accion.accionId,
      entidadId,
      descripcion: accion.construirDescripcion(valores),
      detalle: { ...valores },
    }).subscribe({
      next: (resp) => {
        this.enviando.set(false);
        this.ultimoRegistro.set(resp.data);
        this.valores.set({});
      },
      error: (err) => {
        this.enviando.set(false);
        this.error.set(err?.error?.mensaje ?? 'No se pudo conectar con la API. Verifica que api-gimnasio esté corriendo en el puerto 53129.');
      },
    });
  }
}

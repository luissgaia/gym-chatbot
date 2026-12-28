import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { BitacoraService, UsuarioService } from '../../core/api.services';
import {
  ENTIDADES_BITACORA, MODULOS_TODOS, NOMBRE_MODULO, OPERACIONES_BITACORA,
} from '../../core/modulos';
import type { FiltrosBitacora, RegistroBitacora } from '../../core/models';

function fechaInput(fecha: Date): string {
  const y = fecha.getFullYear();
  const m = String(fecha.getMonth() + 1).padStart(2, '0');
  const d = String(fecha.getDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
}

@Component({
  selector: 'app-bitacora',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DatePipe],
  template: `
    <div class="mx-auto max-w-7xl space-y-5">
      <header class="flex flex-wrap items-end justify-between gap-3">
        <div>
          <p class="text-xs font-semibold uppercase tracking-widest text-brand-600">Auditoría</p>
          <h2 class="mt-1 text-2xl font-bold tracking-tight text-slate-900">Bitácora</h2>
          <p class="mt-1 max-w-3xl text-sm text-slate-500">
            Qué pasó, quién lo hizo, en qué módulo y cuándo. Cada acción registrada por los módulos queda aquí y el asistente puede consultarla.
          </p>
        </div>
        <div class="flex flex-wrap gap-2">
          <button type="button" class="btn-secondary !py-2 !text-xs" (click)="cargarUsuarios()">↻ Usuarios</button>
          <button type="button" class="btn-primary !py-2 !text-xs" (click)="cargar()" [disabled]="cargando()">
            {{ cargando() ? 'Cargando…' : '↻ Actualizar' }}
          </button>
        </div>
      </header>

      <section class="card card-pad">
        <form class="space-y-4" (submit)="$event.preventDefault(); cargar(true)">
          <div class="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
            <label class="block">
              <span class="field-label">Usuario</span>
              <select class="field-input" [value]="filtros().usuario" (change)="setFiltro('usuario', $event)">
                <option value="">Todos</option>
                @for (u of usuarios(); track u) { <option [value]="u">{{ u }}</option> }
              </select>
            </label>
            <label class="block">
              <span class="field-label">Módulo</span>
              <select class="field-input" [value]="filtros().modulo" (change)="setFiltro('modulo', $event)">
                <option value="">Todos</option>
                @for (m of modulos; track m.id) { <option [value]="m.id">{{ m.nombre }}</option> }
              </select>
            </label>
            <label class="block">
              <span class="field-label">Operación</span>
              <select class="field-input" [value]="filtros().operacion" (change)="setFiltro('operacion', $event)">
                <option value="">Todas</option>
                @for (o of operaciones; track o) { <option [value]="o">{{ o }}</option> }
              </select>
            </label>
            <label class="block">
              <span class="field-label">Entidad</span>
              <select class="field-input" [value]="filtros().entidad" (change)="setFiltro('entidad', $event)">
                <option value="">Todas</option>
                @for (e of entidades; track e) { <option [value]="e">{{ e }}</option> }
              </select>
            </label>
            <label class="block">
              <span class="field-label">Desde</span>
              <input class="field-input" type="date" [value]="filtros().desde" (change)="setFiltro('desde', $event)" />
            </label>
            <label class="block">
              <span class="field-label">Hasta</span>
              <input class="field-input" type="date" [value]="filtros().hasta" (change)="setFiltro('hasta', $event)" />
            </label>
            <label class="block lg:col-span-2">
              <span class="field-label">Buscar en descripción, usuario o detalle</span>
              <input class="field-input" type="search" placeholder="Ej. María, caminadora, PAG-1045…"
                [value]="filtros().busqueda" (input)="setFiltro('busqueda', $event)" />
            </label>
          </div>

          <div class="flex flex-wrap items-center gap-2">
            <div class="flex flex-wrap gap-1.5">
              <button type="button" class="rounded-lg border border-slate-200 px-2.5 py-1.5 text-xs font-semibold text-slate-600 hover:bg-slate-50" (click)="rangoRapido(0)">Hoy</button>
              <button type="button" class="rounded-lg border border-slate-200 px-2.5 py-1.5 text-xs font-semibold text-slate-600 hover:bg-slate-50" (click)="rangoRapido(6)">7 días</button>
              <button type="button" class="rounded-lg border border-slate-200 px-2.5 py-1.5 text-xs font-semibold text-slate-600 hover:bg-slate-50" (click)="rangoRapido(29)">30 días</button>
              <button type="button" class="rounded-lg border border-slate-200 px-2.5 py-1.5 text-xs font-semibold text-slate-600 hover:bg-slate-50" (click)="rangoRapido(-1)">Todo</button>
            </div>
            <label class="ml-1 inline-flex items-center gap-2 text-xs font-medium text-slate-600">
              <input type="checkbox" class="size-4 rounded border-slate-300" [checked]="filtros().incluirArchivados"
                (change)="setCheck('incluirArchivados', $event)" />
              Incluir archivados
            </label>
            <div class="ml-auto flex gap-2">
              <button type="button" class="btn-secondary !py-2 !text-xs" (click)="limpiar()">Limpiar filtros</button>
            </div>
          </div>
        </form>
      </section>

      <section class="card overflow-hidden">
        <div class="flex flex-wrap items-center justify-between gap-2 border-b border-slate-100 px-5 py-3.5">
          <p class="text-sm font-semibold text-slate-800">
            {{ total() }} {{ total() === 1 ? 'movimiento' : 'movimientos' }}
          </p>
          <p class="text-xs text-slate-400">Página {{ pagina() }} de {{ paginas() }}</p>
        </div>

        @if (error()) {
          <div class="m-5 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">{{ error() }}</div>
        }

        @if (!cargando() && registros().length === 0 && !error()) {
          <div class="flex flex-col items-center gap-2 px-6 py-14 text-center">
            <span class="text-3xl">🗂️</span>
            <p class="text-sm font-semibold text-slate-700">No hay movimientos con esos filtros</p>
            <p class="max-w-md text-xs text-slate-400">Prueba ampliar el rango de fechas o registrar una acción desde cualquier módulo.</p>
          </div>
        }

        @if (registros().length > 0) {
          <div class="overflow-x-auto">
            <table class="table-base">
              <thead>
                <tr>
                  <th>#</th><th>Fecha</th><th>Usuario</th><th>Módulo</th><th>Operación</th>
                  <th>Entidad</th><th>Descripción</th><th></th>
                </tr>
              </thead>
              <tbody>
                @for (r of registros(); track r.idBitacora) {
                  <tr [class.opacity-50]="r.archivado">
                    <td class="font-mono text-xs font-semibold text-slate-900">{{ r.idBitacora }}</td>
                    <td class="whitespace-nowrap text-xs text-slate-500">{{ r.fecha | date:'dd/MM/yy HH:mm' }}</td>
                    <td class="font-medium text-slate-900">{{ r.usuario }}</td>
                    <td>{{ nombreModulo(r.modulo) }}</td>
                    <td><span class="badge" [class]="claseOperacion(r.operacion)">{{ r.operacion }}</span></td>
                    <td class="text-xs">
                      <span class="font-medium text-slate-700">{{ r.entidad }}</span>
                      @if (r.entidadId) { <span class="block font-mono text-[11px] text-slate-400">{{ r.entidadId }}</span> }
                    </td>
                    <td class="max-w-md text-xs leading-relaxed text-slate-600">{{ r.descripcion }}</td>
                    <td class="whitespace-nowrap">
                      <button type="button" class="rounded-lg border border-slate-200 px-2.5 py-1.5 text-xs font-semibold text-slate-600 transition hover:border-brand-200 hover:bg-brand-50 hover:text-brand-700"
                        (click)="verDetalle(r)">Ver</button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }

        <div class="flex items-center justify-between border-t border-slate-100 px-5 py-3">
          <button type="button" class="btn-secondary !py-2 !text-xs" [disabled]="pagina() <= 1 || cargando()" (click)="irPagina(-1)">← Anterior</button>
          <span class="text-xs text-slate-400">{{ registros().length }} mostrados de {{ total() }}</span>
          <button type="button" class="btn-secondary !py-2 !text-xs" [disabled]="pagina() >= paginas() || cargando()" (click)="irPagina(1)">Siguiente →</button>
        </div>
      </section>
    </div>

    @if (detalle(); as d) {
      <div class="fixed inset-0 z-50 flex justify-end bg-slate-950/40 backdrop-blur-[2px]" (click)="detalle.set(null)">
        <aside class="scrollbar-thin flex h-full w-full max-w-lg flex-col overflow-y-auto bg-white shadow-2xl" (click)="$event.stopPropagation()">
          <header class="sticky top-0 z-10 flex items-center justify-between border-b border-slate-200 bg-white px-5 py-4">
            <div>
              <p class="text-xs font-semibold uppercase tracking-widest text-brand-600">Movimiento #{{ d.idBitacora }}</p>
              <h3 class="mt-0.5 text-lg font-bold text-slate-900">Detalle de bitácora</h3>
            </div>
            <button type="button" class="grid size-9 place-items-center rounded-xl border border-slate-200 text-slate-500 hover:bg-slate-50"
              aria-label="Cerrar detalle" (click)="detalle.set(null)">✕</button>
          </header>
          <div class="space-y-4 p-5">
            <div class="grid grid-cols-2 gap-3 text-sm">
              <div class="rounded-xl bg-slate-50 p-3">
                <p class="text-[10px] font-semibold uppercase tracking-wide text-slate-400">Fecha</p>
                <p class="mt-1 font-medium text-slate-800">{{ d.fecha | date:'dd/MM/yyyy HH:mm:ss' }}</p>
              </div>
              <div class="rounded-xl bg-slate-50 p-3">
                <p class="text-[10px] font-semibold uppercase tracking-wide text-slate-400">Usuario</p>
                <p class="mt-1 font-medium text-slate-800">{{ d.usuario }}</p>
              </div>
              <div class="rounded-xl bg-slate-50 p-3">
                <p class="text-[10px] font-semibold uppercase tracking-wide text-slate-400">Módulo</p>
                <p class="mt-1 font-medium text-slate-800">{{ nombreModulo(d.modulo) }} <span class="font-mono text-[11px] text-slate-400">({{ d.modulo }})</span></p>
              </div>
              <div class="rounded-xl bg-slate-50 p-3">
                <p class="text-[10px] font-semibold uppercase tracking-wide text-slate-400">Operación</p>
                <p class="mt-1"><span class="badge" [class]="claseOperacion(d.operacion)">{{ d.operacion }}</span></p>
              </div>
              <div class="rounded-xl bg-slate-50 p-3">
                <p class="text-[10px] font-semibold uppercase tracking-wide text-slate-400">Entidad</p>
                <p class="mt-1 font-medium text-slate-800">{{ d.entidad }} @if (d.entidadId) { · {{ d.entidadId }} }</p>
              </div>
              <div class="rounded-xl bg-slate-50 p-3">
                <p class="text-[10px] font-semibold uppercase tracking-wide text-slate-400">Estado</p>
                <p class="mt-1 font-medium" [class]="d.archivado ? 'text-rose-600' : 'text-emerald-600'">{{ d.archivado ? 'Archivado' : 'Vigente' }}</p>
              </div>
            </div>
            <div>
              <p class="field-label">Descripción</p>
              <p class="rounded-xl border border-slate-200 p-3 text-sm leading-relaxed text-slate-700">{{ d.descripcion }}</p>
            </div>
            <div>
              <p class="field-label">Detalle capturado</p>
              @if (d.detalle) {
                <pre class="scrollbar-thin max-h-64 overflow-auto rounded-xl bg-slate-950 p-3 font-mono text-[11px] leading-relaxed text-slate-200">{{ formatoDetalle(d.detalle) }}</pre>
              } @else {
                <p class="rounded-xl border border-dashed border-slate-200 p-3 text-xs text-slate-400">Sin detalle adicional.</p>
              }
            </div>
            @if (!d.archivado) {
              <button type="button" class="btn-secondary w-full !border-rose-200 !text-rose-700 hover:!bg-rose-50"
                [disabled]="archivando()" (click)="archivar(d)">
                {{ archivando() ? 'Archivando…' : 'Archivar registro' }}
              </button>
            }
          </div>
        </aside>
      </div>
    }
  `,
})
export class BitacoraComponent {
  private readonly bitacora = inject(BitacoraService);
  private readonly usuarioService = inject(UsuarioService);

  readonly modulos = MODULOS_TODOS;
  readonly operaciones = OPERACIONES_BITACORA;
  readonly entidades = ENTIDADES_BITACORA;

  readonly registros = signal<RegistroBitacora[]>([]);
  readonly total = signal(0);
  readonly pagina = signal(1);
  readonly tamano = 12;
  readonly cargando = signal(false);
  readonly error = signal<string | null>(null);
  readonly usuarios = signal<string[]>([]);
  readonly detalle = signal<RegistroBitacora | null>(null);
  readonly archivando = signal(false);

  readonly paginas = computed(() => Math.max(1, Math.ceil(this.total() / this.tamano)));

  readonly filtros = signal<FiltrosBitacora>(this.filtrosIniciales());
  private debounceBusqueda?: ReturnType<typeof setTimeout>;

  constructor() {
    this.cargar();
    this.cargarUsuarios();
  }

  private filtrosIniciales(): FiltrosBitacora {
    const hasta = new Date();
    const desde = new Date();
    desde.setDate(hasta.getDate() - 6);
    return {
      usuario: '', modulo: '', operacion: '', entidad: '', entidadId: '', busqueda: '',
      desde: fechaInput(desde), hasta: fechaInput(hasta), incluirArchivados: false,
    };
  }

  setFiltro(campo: keyof FiltrosBitacora, evento: Event): void {
    const valor = (evento.target as HTMLInputElement | HTMLSelectElement).value;
    this.filtros.update((f) => ({ ...f, [campo]: valor }));
    if (campo === 'busqueda') {
      clearTimeout(this.debounceBusqueda);
      this.debounceBusqueda = setTimeout(() => this.cargar(true), 300);
      return;
    }
    this.cargar(true);
  }

  setCheck(campo: keyof FiltrosBitacora, evento: Event): void {
    const valor = (evento.target as HTMLInputElement).checked;
    this.filtros.update((f) => ({ ...f, [campo]: valor }));
    this.cargar(true);
  }

  rangoRapido(diasAtras: number): void {
    if (diasAtras < 0) {
      this.filtros.update((f) => ({ ...f, desde: '', hasta: '' }));
    } else {
      const hasta = new Date();
      const desde = new Date();
      desde.setDate(hasta.getDate() - diasAtras);
      this.filtros.update((f) => ({ ...f, desde: fechaInput(desde), hasta: fechaInput(hasta) }));
    }
    this.cargar(true);
  }

  limpiar(): void {
    this.filtros.set(this.filtrosIniciales());
    this.cargar(true);
  }

  cargar(resetPagina = false): void {
    clearTimeout(this.debounceBusqueda);
    if (resetPagina) this.pagina.set(1);
    this.cargando.set(true);
    this.error.set(null);
    const f = this.filtros();
    this.bitacora.listar({ ...f, pagina: this.pagina(), tamanoPagina: this.tamano }).subscribe({
      next: (resp) => {
        this.registros.set(resp.data?.registros ?? []);
        this.total.set(resp.data?.total ?? 0);
        this.cargando.set(false);
      },
      error: (err) => {
        this.cargando.set(false);
        this.registros.set([]);
        this.total.set(0);
        this.error.set(err?.error?.mensaje ?? 'No se pudo leer la bitácora. Verifica que api-gimnasio esté corriendo en el puerto 53129.');
      },
    });
  }

  cargarUsuarios(): void {
    this.bitacora.usuarios().subscribe({
      next: (resp) => this.usuarios.set(resp.data?.usuarios ?? []),
      error: () => this.usuarios.set([]),
    });
  }

  irPagina(delta: number): void {
    const destino = this.pagina() + delta;
    if (destino < 1 || destino > this.paginas()) return;
    this.pagina.set(destino);
    this.cargar();
  }

  verDetalle(registro: RegistroBitacora): void {
    this.detalle.set(registro);
    this.bitacora.detalle(registro.idBitacora).subscribe({
      next: (resp) => { if (resp.data) this.detalle.set(resp.data); },
      error: () => { /* se conserva el registro de la tabla */ },
    });
  }

  archivar(registro: RegistroBitacora): void {
    if (this.archivando()) return;
    this.archivando.set(true);
    this.bitacora.archivar(registro.idBitacora).subscribe({
      next: () => {
        this.archivando.set(false);
        this.detalle.set(null);
        this.cargar();
      },
      error: () => {
        this.archivando.set(false);
        this.error.set('No se pudo archivar el registro.');
      },
    });
  }

  nombreModulo(id: string): string {
    return NOMBRE_MODULO[id] ?? id;
  }

  claseOperacion(operacion: string): string {
    switch ((operacion || '').toUpperCase()) {
      case 'ALTA': return 'bg-emerald-100 text-emerald-700';
      case 'BAJA': return 'bg-rose-100 text-rose-700';
      case 'ACTUALIZACION': return 'bg-amber-100 text-amber-700';
      case 'REEMBOLSO': return 'bg-orange-100 text-orange-700';
      case 'ASIGNACION': return 'bg-violet-100 text-violet-700';
      case 'INSCRIPCION': return 'bg-sky-100 text-sky-700';
      default: return 'bg-blue-100 text-blue-700';
    }
  }

  formatoDetalle(detalle: string): string {
    try {
      return JSON.stringify(JSON.parse(detalle), null, 2);
    } catch {
      return detalle;
    }
  }
}

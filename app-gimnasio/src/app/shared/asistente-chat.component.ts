import { ChangeDetectionStrategy, Component, ElementRef, inject, input, signal, viewChild } from '@angular/core';
import { Router } from '@angular/router';
import { AsistenteService } from '../core/api.services';
import { NOMBRE_MODULO } from '../core/modulos';
import type { ContextoConversacion, MetaAsistente, RespuestaAsistenteData } from '../core/models';

interface MensajeChat {
  rol: 'user' | 'assistant';
  texto: string;
  data?: RespuestaAsistenteData;
  meta?: MetaAsistente;
  sugerencias?: string[];
  error?: boolean;
}

@Component({
  selector: 'app-asistente-chat',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="pointer-events-none fixed inset-x-0 bottom-0 z-50 flex justify-end p-3 sm:p-5">
      <div class="pointer-events-auto flex flex-col items-end gap-3">
        @if (abierto()) {
          <section
            class="flex h-[min(700px,calc(100dvh-1.5rem))] w-[min(450px,calc(100vw-1.5rem))] flex-col overflow-hidden rounded-3xl border border-slate-200 bg-white shadow-2xl"
            aria-label="Asistente del gimnasio"
          >
            <header class="flex items-center gap-3 bg-gradient-to-r from-brand-600 to-brand-800 px-4 py-3.5 text-white">
              <div class="grid size-10 shrink-0 place-items-center rounded-2xl bg-white/15 text-lg">🤖</div>
              <div class="min-w-0 flex-1">
                <h2 class="truncate text-sm font-bold">Asistente Pulso</h2>
                <p class="truncate text-[11px] text-white/75">Bitácora · ejercicios · dietas</p>
              </div>
              <button type="button" class="grid size-9 place-items-center rounded-xl text-white/80 transition hover:bg-white/15 hover:text-white"
                aria-label="Cerrar asistente" (click)="abierto.set(false)">✕</button>
            </header>

            <div #scroller class="scrollbar-thin flex-1 space-y-4 overflow-y-auto bg-slate-50 p-3.5">
              @if (deshabilitado()) {
                <div class="rounded-2xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-800">
                  El asistente está deshabilitado temporalmente. Intenta más tarde.
                </div>
              }

              @if (mensajes().length === 0 && !deshabilitado()) {
                <div class="rounded-2xl border border-slate-200 bg-white p-4 shadow-sm">
                  <p class="text-sm font-semibold text-slate-800">Hola {{ usuario() || 'equipo' }} 👋</p>
                  <p class="mt-1 text-sm leading-relaxed text-slate-600">
                    Puedo consultar la bitácora de acciones del gimnasio, responder dudas sobre
                    ejercicios y dietas, y decirte en qué módulo registrar una acción.
                  </p>
                  <ul class="mt-3 space-y-1.5 text-xs text-slate-500">
                    <li>• «¿Qué pasó hoy en el gimnasio?»</li>
                    <li>• «¿Qué hizo ana esta semana?»</li>
                    <li>• «¿Cómo se hace una sentadilla?»</li>
                    <li>• «Dame una dieta de 1500 calorías»</li>
                  </ul>
                </div>
              }

              @for (m of mensajes(); track $index) {
                @if (m.rol === 'user') {
                  <div class="ml-auto max-w-[86%] whitespace-pre-line rounded-2xl rounded-br-sm bg-brand-600 px-4 py-2.5 text-sm text-white shadow-sm">
                    {{ m.texto }}
                  </div>
                } @else {
                  <div class="flex max-w-[94%] items-start gap-2">
                    <div class="mt-0.5 grid size-7 shrink-0 place-items-center rounded-full bg-brand-100 text-sm">🤖</div>
                    <div class="min-w-0 flex-1 space-y-2">
                      <div class="whitespace-pre-line rounded-2xl rounded-tl-sm border px-4 py-2.5 text-sm shadow-sm"
                        [class]="m.error ? 'border-rose-200 bg-rose-50 text-rose-700' : 'border-slate-200 bg-white text-slate-700'">
                        {{ m.texto }}
                      </div>

                      @if (m.data?.tipo === 'documental' && m.data?.citas?.length) {
                        <div class="space-y-2">
                          @for (cita of m.data?.citas ?? []; track $index) {
                            <article class="rounded-xl border border-slate-200 bg-white p-3 text-xs shadow-sm">
                              <p class="font-semibold text-slate-800">{{ cita.documento }}</p>
                              <p class="mt-0.5 text-[11px] text-slate-400">
                                {{ cita.seccion }}@if (cita.pagina) { · p. {{ cita.pagina }} }@if (cita.version) { · v{{ cita.version }} }
                              </p>
                              <p class="scrollbar-thin mt-1.5 max-h-36 overflow-y-auto whitespace-pre-line leading-relaxed text-slate-600">{{ cita.extracto }}</p>
                            </article>
                          }
                          @if (m.data?.requiereAdvertenciaSalud) {
                            <p class="rounded-xl border border-amber-200 bg-amber-50 px-3 py-2 text-[11px] text-amber-800">
                              Información educativa. No sustituye la valoración de un profesional de la salud.
                            </p>
                          }
                        </div>
                      }

                      @if (m.data?.tipo === 'bitacora' && m.data?.registros?.length) {
                        <div class="space-y-1.5">
                          @for (r of (m.data?.registros ?? []).slice(0, 4); track r.idBitacora) {
                            <article class="rounded-xl border border-slate-200 bg-white p-2.5 text-xs shadow-sm">
                              <div class="flex flex-wrap items-center gap-1.5">
                                <span class="badge" [class]="claseOperacion(r.operacion)">{{ r.operacion }}</span>
                                <span class="font-semibold text-slate-700">{{ nombreModulo(r.modulo) }}</span>
                                <span class="text-slate-400">#{{ r.idBitacora }}</span>
                              </div>
                              <p class="mt-1 leading-relaxed text-slate-600">{{ r.descripcion }}</p>
                              <p class="mt-1 text-[11px] text-slate-400">{{ r.usuario }} · {{ formatoFecha(r.fecha) }}</p>
                            </article>
                          }
                          @if ((m.data?.total ?? 0) > 4) {
                            <p class="text-[11px] text-slate-400">Mostrando 4 de {{ m.data?.total }} acciones.</p>
                          }
                          <button type="button" class="btn-secondary w-full !py-2 !text-xs" (click)="irABitacora()">
                            Abrir bitácora completa
                          </button>
                        </div>
                      }

                      @if (m.data?.tipo === 'navegacion' && m.data?.ruta) {
                        <button type="button" class="btn-primary !py-2 !text-xs" (click)="abrirRuta(m.data!.ruta!)">
                          Ir a {{ m.data?.moduloNombre || 'el módulo' }}
                        </button>
                      }

                      @if (m.meta; as meta) {
                        <p class="flex flex-wrap items-center gap-x-2 gap-y-0.5 text-[10px] text-slate-400">
                          <span class="inline-flex items-center gap-1">
                            <span class="size-1.5 rounded-full" [class]="meta.modo === 'llm' ? 'bg-violet-500' : 'bg-emerald-500'"></span>
                            {{ etiquetaMeta(meta) }}
                          </span>
                          @if (meta.latenciaMs !== null && meta.latenciaMs !== undefined) { <span>· {{ meta.latenciaMs }} ms</span> }
                        </p>
                      }

                      @if ($index === mensajes().length - 1 && m.rol === 'assistant' && m.sugerencias?.length) {
                        <div class="flex flex-wrap gap-1.5">
                          @for (s of m.sugerencias ?? []; track s) {
                            <button type="button" class="rounded-full border border-slate-200 bg-white px-2.5 py-1 text-[11px] font-medium text-slate-600 transition hover:border-brand-300 hover:bg-brand-50 hover:text-brand-700"
                              (click)="enviar(s)">{{ s }}</button>
                          }
                        </div>
                      }
                    </div>
                  </div>
                }
              }

              @if (mensajes().length === 0 && sugerencias().length && !deshabilitado()) {
                <div class="flex flex-wrap gap-1.5">
                  @for (s of sugerencias(); track s) {
                    <button type="button" class="rounded-full border border-brand-200 bg-white px-2.5 py-1.5 text-[11px] font-medium text-brand-700 transition hover:bg-brand-50"
                      (click)="enviar(s)">{{ s }}</button>
                  }
                </div>
              }

              @if (enviando()) {
                <div class="flex items-center gap-2 text-xs text-slate-400">
                  <span class="ml-9 flex gap-1">
                    <span class="size-1.5 animate-bounce rounded-full bg-slate-400 [animation-delay:0ms]"></span>
                    <span class="size-1.5 animate-bounce rounded-full bg-slate-400 [animation-delay:120ms]"></span>
                    <span class="size-1.5 animate-bounce rounded-full bg-slate-400 [animation-delay:240ms]"></span>
                  </span>
                  Consultando…
                </div>
              }
            </div>

            <form class="flex items-end gap-2 border-t border-slate-200 bg-white p-3" (submit)="$event.preventDefault(); enviar()">
              <textarea
                rows="1"
                class="scrollbar-thin max-h-24 flex-1 resize-none rounded-2xl border border-slate-300 px-3.5 py-2.5 text-sm text-slate-800 outline-none transition placeholder:text-slate-400 focus:border-brand-500 focus:ring-4 focus:ring-brand-100"
                placeholder="Pregunta algo del gimnasio…"
                [value]="texto()"
                [disabled]="deshabilitado() || enviando()"
                (input)="texto.set($any($event.target).value)"
                (keydown.enter)="alEnter($event)"
              ></textarea>
              <button type="submit" class="grid size-11 shrink-0 place-items-center rounded-2xl bg-brand-600 text-white shadow-sm transition hover:bg-brand-700 disabled:opacity-40"
                [disabled]="deshabilitado() || enviando() || !texto().trim()" aria-label="Enviar consulta">
                @if (enviando()) {
                  <span class="size-4 animate-spin rounded-full border-2 border-white/40 border-t-white"></span>
                } @else {
                  <span aria-hidden="true">➤</span>
                }
              </button>
            </form>
          </section>
        }

        <button type="button" class="relative grid size-14 place-items-center rounded-2xl bg-brand-600 text-2xl text-white shadow-xl transition hover:scale-105 hover:bg-brand-700"
          [attr.aria-label]="abierto() ? 'Cerrar asistente' : 'Abrir asistente'"
          (click)="alternar()">
          @if (abierto()) { <span class="text-xl">✕</span> } @else { <span aria-hidden="true">💬</span> }
          @if (!abierto() && !inicializado()) {
            <span class="absolute -right-0.5 -top-0.5 size-3.5 rounded-full border-2 border-white bg-emerald-500"></span>
          }
        </button>
      </div>
    </div>
  `,
})
export class AsistenteChatComponent {
  private readonly asistente = inject(AsistenteService);
  private readonly router = inject(Router);
  private readonly scroller = viewChild<ElementRef<HTMLDivElement>>('scroller');

  readonly usuario = input<string>('');
  readonly modulo = input<string>('');

  readonly abierto = signal(false);
  readonly inicializado = signal(false);
  readonly deshabilitado = signal(false);
  readonly enviando = signal(false);
  readonly texto = signal('');
  readonly mensajes = signal<MensajeChat[]>([]);
  readonly sugerencias = signal<string[]>([]);
  readonly contexto = signal<ContextoConversacion | null>(null);

  alternar(): void {
    this.abierto.update((v) => !v);
    if (this.abierto() && !this.inicializado()) {
      this.inicializar();
    }
  }

  private inicializar(): void {
    this.inicializado.set(true);
    this.asistente.estado().subscribe({
      next: (resp) => {
        if (!resp.data?.habilitado) {
          this.deshabilitado.set(true);
          return;
        }
        this.cargarSugerencias();
      },
      error: () => this.deshabilitado.set(true),
    });
  }

  private cargarSugerencias(): void {
    this.asistente.sugerencias(this.usuario(), this.modulo()).subscribe({
      next: (resp) => this.sugerencias.set(resp.data ?? []),
      error: () => this.sugerencias.set([
        '¿Qué pasó hoy en el gimnasio?',
        '¿Cómo se hace una sentadilla?',
        'Dame una dieta de 1500 calorías',
      ]),
    });
  }

  alEnter(evento: Event): void {
    const te = evento as KeyboardEvent;
    if (te.shiftKey) return;
    evento.preventDefault();
    this.enviar();
  }

  enviar(textoForzado?: string): void {
    const mensaje = (textoForzado ?? this.texto()).trim();
    if (!mensaje || this.enviando() || this.deshabilitado()) return;
    this.mensajes.update((lista) => [...lista, { rol: 'user', texto: mensaje }]);
    this.texto.set('');
    this.enviando.set(true);
    this.desplazar();

    this.asistente.consultar({
      mensaje,
      usuario: this.usuario(),
      modulo: this.modulo(),
      contexto: this.contexto(),
    }).subscribe({
      next: (resp) => {
        const data = resp.data;
        const textoRespuesta = resp.mensaje || data?.mensaje || 'Sin respuesta del asistente.';
        this.mensajes.update((lista) => [...lista, {
          rol: 'assistant',
          texto: textoRespuesta,
          data,
          meta: data?.meta,
          sugerencias: data?.sugerencias ?? [],
        }]);
        if (data?.tipo === 'bitacora') {
          this.contexto.set({
            tipo: 'bitacora',
            modulo: data.filtros?.['modulo'] ?? null,
            usuario: data.filtros?.['usuario'] ?? null,
            entidad: data.filtros?.['entidad'] ?? null,
            operacion: data.filtros?.['operacion'] ?? null,
          });
        } else if (data?.tipo === 'documental') {
          this.contexto.set({
            tipo: 'documental',
            documentoId: data.citas?.[0]?.documentoId ?? null,
            modulo: this.modulo() || null,
          });
        } else {
          this.contexto.set(null);
        }
        this.enviando.set(false);
        this.desplazar();
      },
      error: (err) => {
        this.mensajes.update((lista) => [...lista, {
          rol: 'assistant',
          texto: err?.error?.mensaje ?? 'No pude conectar con el asistente. Revisa que la API esté disponible.',
          error: true,
        }]);
        this.enviando.set(false);
        this.desplazar();
      },
    });
  }

  private desplazar(): void {
    setTimeout(() => {
      const el = this.scroller()?.nativeElement;
      if (el) el.scrollTop = el.scrollHeight;
    }, 30);
  }

  irABitacora(): void {
    this.abierto.set(false);
    this.router.navigate(['/inicio', this.usuario(), 'bitacora']);
  }

  abrirRuta(ruta: string): void {
    this.abierto.set(false);
    this.router.navigateByUrl(ruta);
  }

  nombreModulo(id: string): string {
    return NOMBRE_MODULO[id] ?? id;
  }

  formatoFecha(fecha: string): string {
    const d = new Date(fecha);
    if (Number.isNaN(d.getTime())) return fecha;
    return d.toLocaleString('es-MX', { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' });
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

  etiquetaMeta(meta: MetaAsistente): string {
    const base = meta.modo === 'llm'
      ? `LLM · ${meta.modelo ?? 'Bedrock'}`
      : meta.modo === 'mock' ? 'simulado' : 'determinístico';
    const rec = meta.recuperacion === 'semantica'
      ? ' · RAG semántico'
      : meta.recuperacion === 'lexica_fallback' ? ' · léxico (fallback)' : '';
    return base + rec;
  }
}

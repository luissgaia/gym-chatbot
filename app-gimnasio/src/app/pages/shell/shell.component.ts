import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { UsuarioService } from '../../core/api.services';
import { MODULOS, MODULO_BITACORA, type ModuloNav } from '../../core/modulos';
import { AsistenteChatComponent } from '../../shared/asistente-chat.component';

@Component({
  selector: 'app-shell',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, AsistenteChatComponent],
  template: `
    <div class="min-h-dvh bg-[#f4f6fb] text-slate-900">
      @if (menuMovil()) {
        <div class="fixed inset-0 z-30 bg-slate-950/40 lg:hidden" (click)="menuMovil.set(false)"></div>
      }

      <aside
        class="fixed inset-y-0 left-0 z-40 flex w-72 flex-col border-r border-slate-200 bg-slate-950 text-slate-200 transition-transform duration-200 lg:translate-x-0"
        [class.-translate-x-full]="!menuMovil()"
      >
        <div class="flex items-center gap-3 border-b border-white/10 px-5 py-5">
          <span class="grid size-10 place-items-center rounded-2xl bg-brand-500 text-xl">💪</span>
          <div class="min-w-0">
            <p class="truncate text-base font-bold tracking-tight text-white">Pulso Gym</p>
            <p class="truncate text-[11px] text-slate-400">Administración integral</p>
          </div>
          <button type="button" class="ml-auto rounded-lg p-1.5 text-slate-400 hover:bg-white/10 hover:text-white lg:hidden"
            aria-label="Cerrar menú" (click)="menuMovil.set(false)">✕</button>
        </div>

        <nav class="scrollbar-thin flex-1 space-y-5 overflow-y-auto px-3 py-4" aria-label="Módulos del gimnasio">
          @for (seccion of secciones(); track seccion.titulo) {
            <div>
              <p class="px-3 pb-2 text-[10px] font-bold uppercase tracking-[0.16em] text-slate-500">{{ seccion.titulo }}</p>
              <ul class="space-y-1">
                @for (m of seccion.modulos; track m.id) {
                  <li>
                    <a
                      [routerLink]="['/inicio', usuario(), m.ruta]"
                      routerLinkActive="!bg-white !text-slate-900 !shadow-sm"
                      [routerLinkActiveOptions]="{ exact: true }"
                      class="group flex items-center gap-3 rounded-xl px-3 py-2.5 text-sm font-medium text-slate-300 transition hover:bg-white/5 hover:text-white"
                      (click)="menuMovil.set(false)"
                    >
                      <span class="grid size-8 shrink-0 place-items-center rounded-lg bg-white/10 text-base group-hover:bg-white/15">{{ m.icono }}</span>
                      <span class="min-w-0 flex-1 truncate">{{ m.nombre }}</span>
                    </a>
                  </li>
                }
              </ul>
            </div>
          }
        </nav>

        <div class="border-t border-white/10 p-4">
          <div class="flex items-center gap-3 rounded-2xl bg-white/5 p-3">
            <span class="grid size-9 shrink-0 place-items-center rounded-full bg-brand-500 text-sm font-bold uppercase text-white">
              {{ inicialUsuario() }}
            </span>
            <div class="min-w-0 flex-1">
              <p class="truncate text-sm font-semibold text-white">{{ usuario() }}</p>
              <p class="text-[11px] text-slate-400">Sesión activa</p>
            </div>
            <a routerLink="/login" class="rounded-lg px-2 py-1.5 text-[11px] font-semibold text-slate-400 transition hover:bg-white/10 hover:text-white"
              title="Cambiar usuario">Salir</a>
          </div>
        </div>
      </aside>

      <div class="flex min-h-dvh flex-col lg:pl-72">
        <header class="sticky top-0 z-20 flex flex-wrap items-center gap-3 border-b border-slate-200 bg-white/90 px-4 py-3 backdrop-blur sm:px-6">
          <button type="button" class="grid size-10 place-items-center rounded-xl border border-slate-200 text-slate-600 lg:hidden"
            aria-label="Abrir menú" (click)="menuMovil.set(true)">☰</button>
          <div class="min-w-0 flex-1">
            <p class="text-[11px] font-semibold uppercase tracking-wide text-slate-400">Administración de gimnasio</p>
            <h1 class="truncate text-base font-bold text-slate-900 sm:text-lg">{{ moduloActualNombre() }}</h1>
          </div>
          <a [routerLink]="['/inicio', usuario(), 'bitacora']"
            class="hidden items-center gap-2 rounded-xl border border-slate-200 bg-white px-3 py-2 text-xs font-semibold text-slate-600 transition hover:border-brand-200 hover:bg-brand-50 hover:text-brand-700 sm:inline-flex">
            🗂️ Ver bitácora
          </a>
          <span class="inline-flex items-center gap-2 rounded-xl bg-slate-100 px-3 py-2 text-xs font-semibold text-slate-700">
            <span class="size-2 rounded-full bg-emerald-500"></span>{{ usuario() }}
          </span>
        </header>

        <main class="flex-1 px-4 py-6 sm:px-6 lg:px-8">
          <router-outlet />
        </main>

        <footer class="flex flex-wrap items-center justify-between gap-2 border-t border-slate-200 px-4 py-4 text-xs text-slate-400 sm:px-6">
          <span>© {{ anio }} Pulso Gym · Demo de administración con bitácora y asistente</span>
          <span class="font-mono">/#/inicio/{{ usuario() }}/{{ moduloActual() }}</span>
        </footer>
      </div>

      <app-asistente-chat [usuario]="usuario()" [modulo]="moduloActual()" />
    </div>
  `,
})
export class ShellComponent {
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly usuarioService = inject(UsuarioService);

  readonly usuario = signal('');
  readonly menuMovil = signal(false);
  readonly moduloActual = signal('inicio');
  readonly anio = new Date().getFullYear();

  readonly inicialUsuario = computed(() => (this.usuario().trim()[0] ?? 'U').toUpperCase());
  readonly moduloActualNombre = computed(() => {
    const id = this.moduloActual();
    return [...MODULOS, MODULO_BITACORA].find((m) => m.id === id)?.nombre ?? 'Panel general';
  });

  readonly secciones = computed(() => {
    const secciones: { titulo: string; modulos: ModuloNav[] }[] = [
      { titulo: 'Operación diaria', modulos: MODULOS.filter((m) => m.seccion === 'Operación diaria') },
      { titulo: 'Servicios', modulos: MODULOS.filter((m) => m.seccion === 'Servicios') },
      { titulo: 'Recursos', modulos: [...MODULOS.filter((m) => m.seccion === 'Recursos'), MODULO_BITACORA] },
    ];
    return secciones;
  });

  constructor() {
    this.route.paramMap.subscribe((params) => {
      const valor = params.get('usuario') || 'invitado';
      this.usuario.set(valor);
      this.usuarioService.usuario.set(valor);
    });
    this.actualizarModulo(this.router.url);
    this.router.events.pipe(filter((e) => e instanceof NavigationEnd)).subscribe((e) => {
      const url = (e as NavigationEnd).urlAfterRedirects;
      this.actualizarModulo(url);
    });
  }

  private actualizarModulo(url: string): void {
    const limpia = url.split('?')[0].split('#')[0];
    const partes = limpia.split('/').filter(Boolean);
    const modulo = partes[2] ?? 'inicio';
    this.moduloActual.set(modulo || 'inicio');
  }
}

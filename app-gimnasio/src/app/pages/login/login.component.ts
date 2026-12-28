import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';

@Component({
  selector: 'app-login',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="grid min-h-dvh bg-slate-50 lg:grid-cols-[1.05fr_1fr]">
      <section class="relative hidden overflow-hidden bg-slate-950 px-10 py-12 text-white lg:flex lg:flex-col lg:justify-between">
        <div class="absolute -left-24 -top-24 size-96 rounded-full bg-brand-600/30 blur-3xl"></div>
        <div class="absolute -bottom-32 -right-20 size-[28rem] rounded-full bg-emerald-500/20 blur-3xl"></div>

        <div class="relative flex items-center gap-3">
          <span class="grid size-11 place-items-center rounded-2xl bg-brand-500 text-xl">💪</span>
          <div>
            <p class="text-lg font-bold tracking-tight">Pulso Gym</p>
            <p class="text-xs text-slate-400">Administración integral</p>
          </div>
        </div>

        <div class="relative max-w-xl">
          <span class="inline-flex rounded-full border border-white/15 bg-white/5 px-3 py-1 text-xs font-medium text-brand-200">
            Bitácora + asistente documental
          </span>
          <h1 class="mt-5 text-4xl font-bold leading-tight tracking-tight xl:text-5xl">
            Tu gimnasio ordenado,<br /><span class="text-brand-300">cada acción registrada.</span>
          </h1>
          <p class="mt-5 text-base leading-relaxed text-slate-300">
            Socios, membresías, pagos, clases, rutinas y nutrición en un solo panel.
            Cada movimiento queda en la bitácora y el asistente responde con datos
            verificables y documentación de ejercicios y dietas.
          </p>
        </div>

        <div class="relative grid grid-cols-3 gap-3 text-sm">
          <div class="rounded-2xl border border-white/10 bg-white/5 p-4">
            <p class="text-2xl font-bold text-white">10</p>
            <p class="mt-1 text-xs text-slate-400">módulos operativos</p>
          </div>
          <div class="rounded-2xl border border-white/10 bg-white/5 p-4">
            <p class="text-2xl font-bold text-white">Bitácora</p>
            <p class="mt-1 text-xs text-slate-400">auditoría de cada acción</p>
          </div>
          <div class="rounded-2xl border border-white/10 bg-white/5 p-4">
            <p class="text-2xl font-bold text-white">RAG</p>
            <p class="mt-1 text-xs text-slate-400">ejercicios y dietas</p>
          </div>
        </div>
      </section>

      <section class="flex items-center justify-center px-5 py-10 sm:px-8">
        <div class="w-full max-w-md">
          <div class="mb-8 flex items-center gap-3 lg:hidden">
            <span class="grid size-11 place-items-center rounded-2xl bg-brand-600 text-xl text-white">💪</span>
            <div>
              <p class="text-lg font-bold text-slate-900">Pulso Gym</p>
              <p class="text-xs text-slate-500">Administración integral</p>
            </div>
          </div>

          <div class="card card-pad">
            <p class="text-xs font-semibold uppercase tracking-widest text-brand-600">Acceso</p>
            <h2 class="mt-2 text-2xl font-bold tracking-tight text-slate-900">Inicia sesión</h2>
            <p class="mt-2 text-sm leading-relaxed text-slate-500">
              Escribe tu nombre de usuario. Lo usaremos para registrar tus acciones en la bitácora.
            </p>

            <form class="mt-6 space-y-4" (submit)="$event.preventDefault(); iniciarSesion()">
              <label class="block">
                <span class="field-label">Nombre de usuario</span>
                <input
                  class="field-input !py-3 text-base"
                  type="text"
                  name="usuario"
                  autocomplete="username"
                  placeholder="Ej. ana, luis o sandbox"
                  [value]="usuario()"
                  (input)="usuario.set($any($event.target).value); error.set(null)"
                  autofocus
                />
              </label>

              @if (error()) {
                <p class="rounded-xl border border-rose-200 bg-rose-50 px-3 py-2 text-xs font-medium text-rose-700">{{ error() }}</p>
              }

              <button type="submit" class="btn-primary w-full !py-3 text-base">
                Iniciar sesión
                <span aria-hidden="true">→</span>
              </button>
            </form>

            <div class="mt-6 border-t border-slate-100 pt-4 text-xs leading-relaxed text-slate-400">
              Al entrar se abrirá el panel en
              <code class="rounded bg-slate-100 px-1.5 py-0.5 font-mono text-[11px] text-slate-600">/#/inicio/{{ usuario() || 'tu-usuario' }}</code>
            </div>
          </div>
        </div>
      </section>
    </main>
  `,
})
export class LoginComponent {
  private readonly router = inject(Router);
  readonly usuario = signal('');
  readonly error = signal<string | null>(null);

  iniciarSesion(): void {
    const valor = this.usuario().trim();
    if (!valor) {
      this.error.set('Ingresa un nombre de usuario para continuar.');
      return;
    }
    if (!/^[a-zA-Z0-9._-]+$/.test(valor)) {
      this.error.set('Usa solo letras, números, punto, guion o guion bajo (sin espacios).');
      return;
    }
    this.router.navigate(['/inicio', valor]);
  }
}

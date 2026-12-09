import { HttpClient } from '@angular/common/http';
import { Directive, effect, ElementRef, inject, input, Renderer2 } from '@angular/core';
import { AuthService } from './auth.service';

@Directive({ selector: 'img[appExerciseImage]' })
export class ExerciseImageDirective {
  readonly appExerciseImage = input<string | null>(null);
  private readonly http = inject(HttpClient);
  private readonly image = inject(ElementRef<HTMLImageElement>);
  private readonly renderer = inject(Renderer2);
  private readonly auth = inject(AuthService);

  constructor() {
    effect(onCleanup => {
      const reference = this.appExerciseImage();
      const owner = this.auth.user()?.id;
      const element = this.image.nativeElement;
      this.renderer.setAttribute(element, 'src', '/assets/default-exercise.svg');
      this.renderer.removeAttribute(element, 'title');
      if (!reference) return;
      if (!reference.startsWith('/api/')) {
        if (reference.startsWith('/assets/') || reference.startsWith('blob:')) {
          this.renderer.setAttribute(element, 'src', reference);
        }
        return;
      }
      if (!owner || !/^\/api\/exercises\/\d+\/images\/[0-9a-f]{32}\/(png|jpg)$/.test(reference)) return;
      let objectUrl: string | null = null;
      const subscription = this.http.get(reference, { responseType: 'blob' }).subscribe({
        next: blob => {
          objectUrl = URL.createObjectURL(blob);
          this.renderer.setAttribute(element, 'src', objectUrl);
        },
        error: error => {
          this.renderer.setAttribute(element, 'title', 'Não foi possível carregar a imagem.');
          console.error('Não foi possível carregar a imagem do exercício.', error);
        },
      });
      onCleanup(() => {
        subscription.unsubscribe();
        if (objectUrl) URL.revokeObjectURL(objectUrl);
      });
    });
  }
}

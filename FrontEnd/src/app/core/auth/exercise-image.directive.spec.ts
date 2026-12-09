import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AuthService } from './auth.service';
import { ExerciseImageDirective } from './exercise-image.directive';

@Component({
  imports: [ExerciseImageDirective],
  template: '<img [appExerciseImage]="reference()">',
})
class TestImage {
  reference = signal<string | null>(null);
}

describe('ExerciseImageDirective', () => {
  it('carrega imagem pessoal autenticada e libera o objeto ao trocar de usuário', () => {
    const user = signal<{ id: string } | null>({ id: 'a' });
    TestBed.configureTestingModule({
      imports: [TestImage],
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: AuthService, useValue: { user } }],
    });
    const createUrl = vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:private');
    const revokeUrl = vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => {});
    const fixture = TestBed.createComponent(TestImage);
    const http = TestBed.inject(HttpTestingController);
    fixture.componentInstance.reference.set('/api/exercises/7/images/0123456789abcdef0123456789abcdef/png');
    fixture.detectChanges();
    http.expectOne('/api/exercises/7/images/0123456789abcdef0123456789abcdef/png').flush(new Blob(['image']));
    expect(fixture.nativeElement.querySelector('img').getAttribute('src')).toBe('blob:private');
    user.set(null);
    fixture.detectChanges();
    expect(revokeUrl).toHaveBeenCalledWith('blob:private');
    expect(fixture.nativeElement.querySelector('img').getAttribute('src')).toBe('/assets/default-exercise.svg');
    fixture.destroy();
    http.verify();
    createUrl.mockRestore();
    revokeUrl.mockRestore();
  });
});

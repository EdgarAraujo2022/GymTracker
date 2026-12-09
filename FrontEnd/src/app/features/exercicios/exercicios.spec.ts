import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AuthService } from '../../core/auth/auth.service';
import { Exercicios } from './exercicios';

describe('Exercicios', () => {
  let fixture: ComponentFixture<Exercicios>;
  let http: HttpTestingController;
  beforeEach(async () => {
    const user = signal({ id: 'a', name: 'A', email: 'a@example.com' });
    await TestBed.configureTestingModule({
      imports: [Exercicios],
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: AuthService, useValue: { user } }],
    }).compileComponents();
    fixture = TestBed.createComponent(Exercicios);
    http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    http.expectOne('/api/muscle-groups?includeInactive=true').flush([
      { id: 1, name: 'Peito', description: null, isActive: true, imageReference: null },
      { id: 2, name: 'Costas', description: null, isActive: false, imageReference: null },
    ]);
    http.expectOne('/api/exercises?includeInactive=true').flush([
      { id: 1, muscleGroupId: 2, muscleGroupName: 'Costas', name: 'Remada', description: null, isActive: true, imageReference: null },
      { id: 2, muscleGroupId: 1, muscleGroupName: 'Peito', name: 'Supino', description: 'Descrição padrão', isActive: true, imageReference: '/assets/img/treino/peito_supino_reto.png', isDefault: true },
      { id: 3, muscleGroupId: 2, muscleGroupName: 'Costas', name: 'Elevação', description: null, isActive: false, imageReference: null },
    ]);
    fixture.detectChanges();
  });
  afterEach(() => http.verify());

  it('identifica o exercício padrão, mostra sua descrição e imagem e não oferece edição', () => {
    const cards = fixture.nativeElement.querySelectorAll('.exercise-card');
    expect(cards[1].textContent).toContain('Padrão');
    expect(cards[1].querySelector('.card-heading .default-badge')?.textContent).toContain('Padrão');
    expect(cards[1].querySelector('.card-heading .status-badge')).toBeNull();
    expect(cards[0].querySelector('.status-badge')?.textContent).toContain('Ativo');
    expect(cards[2].querySelector('.status-badge')?.textContent).toContain('Inativo');
    expect(cards[1].textContent).toContain('Descrição padrão');
    expect(cards[1].querySelector('img').getAttribute('src')).toBe('/assets/img/treino/peito_supino_reto.png');
    expect(cards[1].querySelector('button')).toBeNull();
    expect(cards[0].querySelector('button')).not.toBeNull();
  });

  it('mantém a situação visível se um exercício padrão estiver inativo', () => {
    fixture.componentInstance.data.reload();
    http.expectOne('/api/exercises?includeInactive=true').flush([
      { id: 2, muscleGroupId: 1, muscleGroupName: 'Peito', name: 'Supino', description: null, isActive: false, imageReference: null, isDefault: true },
    ]);
    http.expectOne('/api/muscle-groups?includeInactive=true').flush([
      { id: 1, name: 'Peito', description: null, isActive: true, imageReference: null },
    ]);
    fixture.detectChanges();
    const card = fixture.nativeElement.querySelector('.exercise-card');
    expect(card.querySelector('.default-badge')?.textContent).toContain('Padrão');
    expect(card.querySelector('.status-badge')?.textContent).toContain('Inativo');
  });

  it('combina nome sem acentos, grupo inativo e situação, e permite limpar os filtros', () => {
    const component = fixture.componentInstance;
    fixture.nativeElement.querySelector('.filter-toggle').click();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelectorAll('.exercise-card')).toHaveLength(3);
    const groupOptions = [...fixture.nativeElement.querySelectorAll('#filter-muscle-group option')].map(option => option.textContent.trim());
    expect(groupOptions).toContain('Costas (pessoal) (inativo)');
    component.filters.patchValue({ name: ' ELEVACAO ', muscleGroupId: 2, status: 'inactive' });
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelectorAll('.exercise-card')).toHaveLength(1);
    expect(fixture.nativeElement.querySelector('.exercise-card h4').textContent).toContain('Elevação');
    component.filters.controls.status.setValue('active');
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.empty-state').textContent).toContain('Nenhum exercício encontrado');
    fixture.nativeElement.querySelector('.exercise-filters button').click();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelectorAll('.exercise-card')).toHaveLength(3);
  });

  it('preserva a edição ao impedir alterações nos filtros até cancelar', () => {
    const component = fixture.componentInstance;
    fixture.nativeElement.querySelector('.filter-toggle').click();
    component.editExercise(component.data.userExercises()[0]);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.exercise-filters fieldset').disabled).toBe(true);
    component.cancelForm();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.exercise-filters fieldset').disabled).toBe(false);
  });

  it('recolhe os filtros inicialmente e preserva os filtros ativos ao fechar e reabrir', () => {
    const toggle: HTMLButtonElement = fixture.nativeElement.querySelector('.filter-toggle');
    const panel: HTMLFormElement = fixture.nativeElement.querySelector('#exercise-filters');
    expect(panel.hidden).toBe(true);
    expect(toggle.getAttribute('aria-expanded')).toBe('false');
    toggle.click();
    fixture.detectChanges();
    expect(panel.hidden).toBe(false);
    fixture.componentInstance.filters.controls.name.setValue('supino');
    fixture.detectChanges();
    expect(toggle.getAttribute('aria-label')).toBe('Filtros, 1 ativo');
    toggle.click();
    fixture.detectChanges();
    expect(panel.hidden).toBe(true);
    expect(fixture.nativeElement.querySelectorAll('.exercise-card')).toHaveLength(1);
    toggle.click();
    fixture.detectChanges();
    expect(panel.hidden).toBe(false);
    expect((fixture.nativeElement.querySelector('#filter-exercise-name') as HTMLInputElement).value).toBe('supino');
  });

  it('valida grupo obrigatório, exibe apenas grupos ativos e permite selecionar imagem', () => {
    const component = fixture.componentInstance;
    component.addExercise();
    component.saveExercise();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('#muscle-group-error')?.textContent).toContain('grupo muscular ativo');
    const options = [...fixture.nativeElement.querySelectorAll('#exercise-muscle-group option')].map(option => option.textContent.trim());
    expect(options).toEqual(['Selecione um grupo muscular', 'Peito']);
    expect(fixture.nativeElement.querySelector('.photo-controls button').disabled).toBe(false);
  });

  it('envia a imagem depois de cadastrar e permite tentar novamente após falha', () => {
    const component = fixture.componentInstance;
    component.addExercise();
    component.form.patchValue({ muscleGroupId: 1, name: 'Novo' });
    const file = new File(['imagem'], 'imagem.png', { type: 'image/png' });
    const createUrl = vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:preview');
    const revokeUrl = vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => {});
    component.selectImage({ target: { files: [file], value: '' } } as unknown as Event);
    expect(component.imagePreview()).toBe('blob:preview');
    component.saveExercise();
    http.expectOne({ method: 'POST', url: '/api/exercises' }).flush({
      id: 4, muscleGroupId: 1, muscleGroupName: 'Peito', name: 'Novo', description: null, isActive: true, imageReference: null,
    });
    const upload = http.expectOne({ method: 'PUT', url: '/api/exercises/4/image' });
    expect(upload.request.body.get('file')).toBe(file);
    upload.flush({}, { status: 500, statusText: 'Erro' });
    expect(component.editingId()).toBe(4);
    expect(component.feedback()?.message).toContain('dados foram salvos');
    component.saveExercise();
    http.expectOne({ method: 'PUT', url: '/api/exercises/4/image' }).flush({
      id: 4, muscleGroupId: 1, muscleGroupName: 'Peito', name: 'Novo', description: null, isActive: true, imageReference: null,
    });
    expect(component.feedback()?.type).toBe('success');
    expect(revokeUrl).toHaveBeenCalledWith('blob:preview');
    createUrl.mockRestore();
    revokeUrl.mockRestore();
  });

  it('permite inativar exercício cujo grupo muscular está inativo', () => {
    const component = fixture.componentInstance;
    component.editExercise(component.data.userExercises()[0]);
    component.form.controls.active.setValue(false);
    component.saveExercise();
    const status = http.expectOne('/api/exercises/1/active');
    status.flush({ id: 1, muscleGroupId: 2, muscleGroupName: 'Costas', name: 'Remada', description: null, isActive: false, imageReference: null });
    expect(component.feedback()?.type).toBe('success');
    expect(component.data.userExercises()[0].active).toBe(false);
  });
});

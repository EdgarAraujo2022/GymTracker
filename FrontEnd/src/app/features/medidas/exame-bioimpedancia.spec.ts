import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { EvolucaoCorporal } from './evolucao-corporal';
import { ExameBioimpedanciaService, ExameLido } from './exame-bioimpedancia.service';
import { Medidas } from './medidas';
import { BodyComposition, BodyMeasurement } from './medidas-data.service';

const values = {
  skeletalMuscleKg: 30.5, bodyFatKg: 15, bodyFatPercent: 21.4, visceralFatLevel: 5, bodyWaterL: 40.2, basalMetabolicRateKcal: 1550,
  score: 80, leanRightArmKg: 2.51, leanLeftArmKg: 2.48, leanTrunkKg: 22.1, leanRightLegKg: 8, leanLeftLegKg: 8.05,
};
const composition: BodyComposition = { examType: 'InBodyMyNutri', ...values };
const exam: ExameLido = { measuredOn: '2026-03-05', weightKg: 70, consistent: true, values };
const empty = { weightKg: null, neckCm: null, chestCm: null, abdomenCm: null, hipsCm: null, thighCm: null, bicepsCm: null, calfCm: null, composition: null };

describe('Exame de bioimpedância', () => {
  const read = vi.fn<ExameBioimpedanciaService['read']>();
  let http: HttpTestingController;

  beforeEach(() => {
    read.mockReset().mockResolvedValue(exam);
    TestBed.configureTestingModule({ providers: [
      provideRouter([]), provideHttpClient(), provideHttpClientTesting(),
      { provide: AuthService, useValue: { user: signal({ id: 'a', name: 'A', email: 'a@example.com' }) } },
      { provide: ExameBioimpedanciaService, useValue: { read } },
    ] });
    http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => http.verify());

  function open<T>(component: new () => T, response: BodyMeasurement[]): { fixture: ComponentFixture<T>; page: HTMLElement } {
    const fixture = TestBed.createComponent(component);
    fixture.detectChanges();
    http.expectOne('/api/body-measurements').flush(response);
    fixture.detectChanges();
    return { fixture, page: fixture.nativeElement };
  }
  const button = (page: Element, text: string) => [...page.querySelectorAll('button')].find(item => item.textContent!.includes(text))!;
  const field = (page: Element, label: string) => [...page.querySelectorAll('form label')].find(item => item.textContent!.trim().startsWith(label))!.querySelector('input')!;
  const submit = (page: HTMLElement) => page.querySelector('form')!.dispatchEvent(new Event('submit'));
  function chooseExamType(page: HTMLElement, index: number): void {
    const select = page.querySelector<HTMLSelectElement>('form select')!;
    select.selectedIndex = index;
    select.dispatchEvent(new Event('change'));
  }
  async function upload(fixture: ComponentFixture<unknown>, page: HTMLElement): Promise<void> {
    chooseExamType(page, 1);
    fixture.detectChanges();
    const input = page.querySelector<HTMLInputElement>('input[type="file"]')!;
    Object.defineProperty(input, 'files', { value: [new File(['x'], 'exame.pdf')] });
    input.dispatchEvent(new Event('change'));
    await new Promise(resolve => setTimeout(resolve));
    fixture.detectChanges();
  }

  it('preenche o formulário com o PDF e só grava ao salvar', async () => {
    const { fixture, page } = open(Medidas, []);
    expect(page.querySelector('input[type="file"]')).toBeNull();
    expect(page.textContent).toContain('Tem o PDF de uma bioimpedância?');
    await upload(fixture, page);
    expect(read).toHaveBeenCalledWith('InBodyMyNutri', expect.any(File));
    expect(field(page, 'Data').value).toBe('2026-03-05');
    expect(field(page, 'Peso').value).toBe('70');
    expect(field(page, 'Gordura corporal').value).toBe('21.4');
    expect(page.textContent).toContain('Confira os valores antes de salvar');
    submit(page);
    const request = http.expectOne('/api/body-measurements');
    expect(request.request.body).toEqual({ ...empty, measuredOn: '2026-03-05', weightKg: 70, composition });
    request.flush({ ...request.request.body, id: 9 });
    fixture.detectChanges();
    expect(page.querySelector('article')!.textContent).toContain('Exame InBody - MyNutri');
    expect(page.querySelector('article')!.textContent).toContain('21,4%');
  });

  it('completa o registro da mesma data, mantendo as medidas e o peso até o usuário trocar', async () => {
    const { fixture, page } = open(Medidas, [{ ...empty, id: 4, measuredOn: '2026-03-05', weightKg: 69, neckCm: 35 }]);
    await upload(fixture, page);
    expect(page.querySelector('article')!.nextElementSibling!.querySelector('form')).not.toBeNull();
    expect(page.textContent).toContain('o exame será incluído nele');
    expect(field(page, 'Peso').value).toBe('69');
    button(page, 'Usar o peso do exame').click();
    fixture.detectChanges();
    expect(field(page, 'Peso').value).toBe('70');
    submit(page);
    const request = http.expectOne('/api/body-measurements/4');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ ...empty, measuredOn: '2026-03-05', weightKg: 70, neckCm: 35, composition });
    request.flush({ ...request.request.body, id: 4 });
  });

  it('não mistura o exame com um registro em edição de outra data', async () => {
    const { fixture, page } = open(Medidas, [{ ...empty, id: 4, measuredOn: '2026-01-10', weightKg: 69 }]);
    button(page, 'Editar').click();
    fixture.detectChanges();
    await upload(fixture, page);
    expect(page.querySelector('[role="alert"]')!.textContent).toContain('data diferente');
    expect(field(page, 'Data').value).toBe('2026-01-10');
    expect(field(page, 'Gordura corporal').value).toBe('');
  });

  it('avisa sobre PDF não reconhecido, ilegível ou com dados ausentes', async () => {
    const { fixture, page } = open(Medidas, []);
    read.mockResolvedValueOnce(null);
    await upload(fixture, page);
    expect(page.querySelector('[role="alert"]')!.textContent).toContain('não parece ser um exame InBody - MyNutri');

    chooseExamType(page, 0);
    fixture.detectChanges();
    read.mockRejectedValueOnce(new Error());
    await upload(fixture, page);
    expect(page.querySelector('[role="alert"]')!.textContent).toContain('Não foi possível ler o arquivo');

    chooseExamType(page, 0);
    fixture.detectChanges();
    read.mockResolvedValueOnce({ ...exam, consistent: false, values: { ...values, score: null } });
    await upload(fixture, page);
    expect(page.textContent).toContain('Não encontramos: pontuação.');
    expect(page.textContent).toContain('não fecham com o peso');
  });

  it('exige o peso com exame, preserva o exame na edição e avisa ao removê-lo', () => {
    const { fixture, page } = open(Medidas, [{ ...empty, id: 4, measuredOn: '2026-03-05', weightKg: 70, composition }]);
    button(page, 'Editar').click();
    fixture.detectChanges();
    const weight = field(page, 'Peso');
    weight.value = '';
    weight.dispatchEvent(new Event('input'));
    submit(page);
    fixture.detectChanges();
    expect(page.textContent).toContain('Informe o peso do exame.');
    weight.value = '70.5';
    weight.dispatchEvent(new Event('input'));
    submit(page);
    const kept = http.expectOne('/api/body-measurements/4');
    expect(kept.request.body.composition).toEqual(composition);
    kept.flush({ ...kept.request.body, id: 4 });
    fixture.detectChanges();

    button(page, 'Editar').click();
    fixture.detectChanges();
    chooseExamType(page, 0);
    fixture.detectChanges();
    expect(page.textContent).toContain('o exame deste registro será removido');
    submit(page);
    const removed = http.expectOne('/api/body-measurements/4');
    expect(removed.request.body.composition).toBeNull();
    removed.flush({ ...removed.request.body, id: 4 });
  });

  it('mostra a evolução da composição e compara os exames na ordem do tempo', () => {
    const { fixture, page } = open(EvolucaoCorporal, [
      { ...empty, id: 1, measuredOn: '2026-01-05', weightKg: 72, composition: { ...composition, bodyFatPercent: 24, score: null } },
      { ...empty, id: 2, measuredOn: '2026-03-05', weightKg: 70, composition },
      { ...empty, id: 3, measuredOn: '2026-05-05', weightKg: 71, composition: { ...composition, bodyFatPercent: 22 } },
      { ...empty, id: 4, measuredOn: '2026-06-05', weightKg: 71.5 },
    ]);
    expect(page.querySelector('table')).toBeNull();
    button(page, 'Composição corporal').click();
    fixture.detectChanges();
    expect(page.querySelectorAll('.metrics button')).toHaveLength(7);
    expect(button(page, 'Gordura corporal').textContent).toContain('−2 p.p.');

    const row = (label: string) => [...[...page.querySelectorAll('tbody tr')].find(item => item.textContent!.includes(label))!.children].map(cell => cell.textContent);
    expect(row('Gordura corporal')).toEqual(['Gordura corporal', '21,4%', '22%', '+0,6 p.p.']);
    const [before, after] = page.querySelectorAll('select');
    before.value = '1';
    before.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    expect(row('Peso')).toEqual(['Peso', '72 kg', '71 kg', '−1 kg']);
    expect(row('Pontuação')).toEqual(['Pontuação', '—', '80 pontos', '—']);
    after.value = '2';
    after.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    expect([...before.options].map(option => option.value)).toEqual(['1']);
    expect(row('Peso')).toEqual(['Peso', '72 kg', '70 kg', '−2 kg']);
  });

  it('convida a importar quando há medidas, mas nenhum exame', () => {
    const { fixture, page } = open(EvolucaoCorporal, [{ ...empty, id: 1, measuredOn: '2026-01-05', weightKg: 72 }]);
    button(page, 'Composição corporal').click();
    fixture.detectChanges();
    expect(page.textContent).toContain('Nenhum exame de bioimpedância registrado.');
  });
});

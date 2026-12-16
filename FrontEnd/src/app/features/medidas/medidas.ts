import { NgTemplateOutlet } from '@angular/common';
import { afterNextRender, Component, computed, DestroyRef, effect, ElementRef, inject, Injector, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { apiErrorMessage } from '../../data-access/api-error-message';
import { ExameBioimpedanciaService, ExameLido } from './exame-bioimpedancia.service';
import {
  BODY_METRICS, BodyExamType, BodyMeasurement, BodyMeasurementInput, COMPOSITION_METRICS, EXAM_TYPES,
  formatDate, formatValue, LEAN_METRICS, MedidasDataService,
} from './medidas-data.service';

function today(): string {
  const now = new Date();
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
}

function dateInRange(control: AbstractControl<string>): ValidationErrors | null {
  return control.value && (control.value < '1900-01-01' || control.value > today()) ? { dateRange: true } : null;
}

function anyMeasurement(form: AbstractControl): ValidationErrors | null {
  return BODY_METRICS.some(metric => form.get(metric.key)?.value != null) ? null : { empty: true };
}

function completeExam(form: AbstractControl): ValidationErrors | null {
  if (!form.get('examType')?.value) return null;
  if (form.get('weightKg')?.value == null) return { examWeight: true };
  return Object.values(form.get('composition')?.value ?? {}).some(value => value != null) ? null : { examEmpty: true };
}

function examIntegerControl(max: number): FormControl<number | null> {
  return new FormControl<number | null>(null, [Validators.min(1), Validators.max(max), Validators.pattern(/^\d+$/)]);
}

function measurementControl(): FormControl<number | null> {
  return new FormControl<number | null>(null, [Validators.min(0.01), Validators.max(999.99), Validators.pattern(/^\d+(\.\d{1,2})?$/)]);
}

@Component({
  selector: 'app-medidas',
  imports: [NgTemplateOutlet, ReactiveFormsModule, RouterLink],
  templateUrl: './medidas.html',
  styleUrl: './medidas.scss',
})
export class Medidas {
  private readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly owner = computed(() => this.auth.user()?.id);
  readonly data = inject(MedidasDataService);
  private readonly exams = inject(ExameBioimpedanciaService);
  private readonly injector = inject(Injector);
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);
  readonly metrics = BODY_METRICS;
  readonly examTypes = EXAM_TYPES;
  readonly compositionMetrics = COMPOSITION_METRICS;
  readonly leanMetrics = LEAN_METRICS;
  readonly today = today;
  readonly formatDate = formatDate;
  readonly formatValue = formatValue;
  readonly editingId = signal<number | null>(null);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly success = signal('');
  readonly importing = signal(false);
  readonly importError = signal('');
  readonly importNotes = signal<string[]>([]);
  /** Peso do exame, quando o formulário já tinha outro valor para a mesma data. */
  readonly examWeight = signal<number | null>(null);
  /** Invalida a leitura em andamento quando o formulário muda de contexto. */
  private importRun = 0;
  readonly form = new FormGroup({
    measuredOn: new FormControl(today(), { nonNullable: true, validators: [Validators.required, dateInRange] }),
    weightKg: measurementControl(),
    neckCm: measurementControl(),
    chestCm: measurementControl(),
    abdomenCm: measurementControl(),
    hipsCm: measurementControl(),
    thighCm: measurementControl(),
    bicepsCm: measurementControl(),
    calfCm: measurementControl(),
    examType: new FormControl<BodyExamType | null>(null),
    composition: new FormGroup({
      skeletalMuscleKg: measurementControl(),
      bodyFatKg: measurementControl(),
      bodyFatPercent: new FormControl<number | null>(null, [Validators.min(0.01), Validators.max(100), Validators.pattern(/^\d+(\.\d{1,2})?$/)]),
      visceralFatLevel: examIntegerControl(99),
      bodyWaterL: measurementControl(),
      basalMetabolicRateKcal: examIntegerControl(9999),
      score: examIntegerControl(200),
      leanRightArmKg: measurementControl(),
      leanLeftArmKg: measurementControl(),
      leanTrunkKg: measurementControl(),
      leanRightLegKg: measurementControl(),
      leanLeftLegKg: measurementControl(),
    }),
  }, [anyMeasurement, completeExam]);

  constructor() {
    const { examType, composition } = this.form.controls;
    composition.disable();
    examType.valueChanges.pipe(takeUntilDestroyed()).subscribe(type => {
      if (type) composition.enable();
      else {
        composition.disable();
        this.cancelImport();
      }
    });
    this.destroyRef.onDestroy(() => this.cancelImport());
    effect(() => {
      this.owner();
      untracked(() => { this.clear(); this.success.set(''); });
    });
  }

  edit(measurement: BodyMeasurement): void {
    if (this.busy()) return;
    const { id, composition, ...values } = measurement;
    this.cancelImport();
    this.form.reset({ ...values, examType: composition?.examType ?? null, composition: composition ?? {} });
    this.editingId.set(id);
    this.error.set('');
    this.success.set('');
  }

  examLabel(type: BodyExamType): string { return EXAM_TYPES.find(item => item.key === type)?.label ?? type; }

  /** O registro em edição tem um exame salvo, mas o formulário está sem exame. */
  removesExam(): boolean {
    return this.form.controls.examType.value === null
      && !!this.data.measurements().find(item => item.id === this.editingId())?.composition;
  }

  async importExam(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    const type = this.form.controls.examType.value;
    if (!file || !type || this.busy()) return;
    this.cancelImport();
    const run = this.importRun;
    this.success.set('');
    this.importing.set(true);
    try {
      const exam = await this.exams.read(type, file);
      if (run !== this.importRun) return;
      this.importing.set(false);
      if (exam) this.applyExam(type, exam);
      else this.importError.set(`Este PDF não parece ser um exame ${this.examLabel(type)}. Confira o arquivo e o tipo de exame.`);
    } catch {
      if (run !== this.importRun) return;
      this.importing.set(false);
      this.importError.set('Não foi possível ler o arquivo. Use o PDF original do exame, com até 10 MB e sem senha.');
    } finally {
      // Permite escolher o mesmo arquivo de novo.
      input.value = '';
    }
  }

  useExamWeight(): void {
    this.form.controls.weightKg.setValue(this.examWeight());
    this.examWeight.set(null);
  }

  cancel(): void { if (!this.busy()) this.clear(); }

  save(): void {
    this.form.markAllAsTouched();
    this.success.set('');
    if (this.form.invalid || this.busy() || this.importing()) return;
    const { examType, composition, ...values } = this.form.getRawValue();
    const input: BodyMeasurementInput = { ...values, composition: examType ? { examType, ...composition } : null };
    const id = this.editingId();
    this.busy.set(true);
    this.error.set('');
    (id === null ? this.data.create(input) : this.data.update(id, input)).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.busy.set(false)),
    ).subscribe({
      next: () => {
        this.clear();
        this.success.set(id === null ? 'Medidas registradas.' : 'Registro atualizado.');
      },
      error: error => this.error.set(apiErrorMessage(error, 'Não foi possível salvar as medidas. Tente novamente.')),
    });
  }

  private applyExam(type: BodyExamType, exam: ExameLido): void {
    const date = formatDate(exam.measuredOn);
    const notes = [`Exame de ${date} lido. Confira os valores antes de salvar.`];
    if (this.editingId() !== null) {
      if (exam.measuredOn !== this.form.controls.measuredOn.value) {
        this.importError.set(`Este exame é de ${date}, data diferente da deste registro. Cancele a edição e importe em Novo registro.`);
        return;
      }
    } else {
      const existing = this.data.measurements().find(item => item.measuredOn === exam.measuredOn);
      if (existing) {
        const typed = this.form.getRawValue();
        this.edit(existing);
        for (const { key } of BODY_METRICS) if (typed[key] !== null) this.form.controls[key].setValue(typed[key]);
        notes.push(existing.composition
          ? 'Esta data já tinha um exame, que será substituído ao salvar.'
          : 'Esta data já tinha um registro; o exame será incluído nele.');
        // O formulário passa para baixo do registro existente, que pode estar fora da tela.
        afterNextRender(() => this.element.nativeElement.querySelector('.editing')?.scrollIntoView?.({ block: 'start' }), { injector: this.injector });
      }
    }

    this.form.patchValue({ measuredOn: exam.measuredOn, examType: type, composition: exam.values });
    const weight = this.form.controls.weightKg;
    if (weight.value === null) weight.setValue(exam.weightKg);
    else if (weight.value !== exam.weightKg) this.examWeight.set(exam.weightKg);

    const missing = [...COMPOSITION_METRICS, ...LEAN_METRICS].filter(metric => exam.values[metric.key] === null);
    if (missing.length) notes.push(`Não encontramos: ${missing.map(metric => metric.label.toLowerCase()).join(', ')}.`);
    if (!exam.consistent) notes.push('Atenção: os valores lidos não fecham com o peso do exame. Compare com o PDF.');
    this.importNotes.set(notes);
  }

  private cancelImport(): void {
    this.importRun++;
    this.importing.set(false);
    this.importError.set('');
    this.importNotes.set([]);
    this.examWeight.set(null);
  }

  private clear(): void {
    this.cancelImport();
    this.editingId.set(null);
    this.error.set('');
    this.form.reset({ measuredOn: today() });
  }
}

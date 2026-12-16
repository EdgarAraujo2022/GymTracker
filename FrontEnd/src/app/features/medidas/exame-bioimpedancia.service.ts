import { Injectable } from '@angular/core';
import { lerInBodyMyNutri } from './exame-inbody-mynutri';
import { BodyExamType, CompositionKey } from './medidas-data.service';

export interface ExameLido {
  /** AAAA-MM-DD */
  measuredOn: string;
  weightKg: number;
  values: Record<CompositionKey, number | null>;
  /** `false` quando os valores lidos não fecham entre si e precisam de conferência. */
  consistent: boolean;
}

const MAX_FILE_BYTES = 10 * 1024 * 1024;
const readers: Record<BodyExamType, (lines: readonly string[]) => ExameLido | null> = { InBodyMyNutri: lerInBodyMyNutri };

/** Lê o PDF do exame no próprio navegador; o arquivo não é enviado nem guardado. */
@Injectable({ providedIn: 'root' })
export class ExameBioimpedanciaService {
  /** Retorna `null` quando o PDF não corresponde ao tipo de exame; rejeita quando não pode ser aberto. */
  async read(type: BodyExamType, file: File): Promise<ExameLido | null> {
    if (file.size > MAX_FILE_BYTES) throw new Error('Arquivo maior que 10 MB.');
    return readers[type](await this.extractText(file));
  }

  /** Textos da primeira página, que contém todo o resultado nos modelos aceitos. */
  private async extractText(file: File): Promise<string[]> {
    // Carregado só ao importar, para não pesar nas demais telas.
    const { getDocument, PDFWorker, VerbosityLevel } = await import('pdfjs-dist/legacy/build/pdf.mjs');
    const data = new Uint8Array(await file.arrayBuffer());
    const port = new Worker(new URL('./pdf.worker', import.meta.url), { type: 'module' });
    const worker = PDFWorker.create({ port });
    const task = getDocument({ data, worker, verbosity: VerbosityLevel.ERRORS });
    try {
      const page = await (await task.promise).getPage(1);
      const content = await page.getTextContent();
      return content.items.flatMap(item => 'str' in item && item.str.trim() ? [item.str.trim()] : []);
    } finally {
      await task.destroy();
      worker.destroy();
      port.terminate();
    }
  }
}

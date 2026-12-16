import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatNumber } from './medidas-data.service';

/** Estimativa de uma atividade concluída; sem valor, orienta a registrar o peso. */
@Component({
  selector: 'app-estimativa-calorias',
  imports: [RouterLink],
  template: `
    @if (calories() != null) {
      <p>Estimativa de gasto: <strong>{{ formatNumber(calories()!) }} kcal</strong></p>
      <small>Valor aproximado, calculado com seu peso e os dados da atividade.</small>
    } @else {
      <p><a routerLink="/medidas">Registre seu peso</a> para ver a estimativa de calorias.</p>
    }
  `,
  styles: `
    :host { display: block; margin: 8px 0; color: #1b2b29; }
    p { margin: 0; font-size: 14px; }
    strong { font-size: 18px; }
    small { color: #49635a; font-size: 12px; }
    a { color: #056d5e; font-weight: 700; }
  `,
})
export class EstimativaCalorias {
  readonly calories = input<number | null | undefined>();
  readonly formatNumber = formatNumber;
}

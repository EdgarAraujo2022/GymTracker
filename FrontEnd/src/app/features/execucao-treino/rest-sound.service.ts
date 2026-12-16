import { Injectable, OnDestroy } from '@angular/core';

export type RestSound = 'start' | 'countdown' | 'end';

interface Note { frequency: number; at: number; duration: number }

const SOUNDS: Record<RestSound, Note[]> = {
  start: [{ frequency: 523, at: 0, duration: .14 }, { frequency: 784, at: .15, duration: .2 }],
  countdown: [{ frequency: 880, at: 0, duration: .1 }],
  end: [
    { frequency: 1047, at: 0, duration: .18 },
    { frequency: 1319, at: .2, duration: .18 },
    { frequency: 1568, at: .4, duration: .5 },
  ],
};

@Injectable({ providedIn: 'root' })
export class RestSoundService implements OnDestroy {
  private context: AudioContext | null = null;

  /** Navegadores só liberam áudio a partir de um toque ou clique do usuário. */
  unlock(): void {
    if (typeof AudioContext === 'undefined') return;
    this.context ??= new AudioContext();
    if (this.context.state !== 'running') void this.context.resume().catch(() => undefined);
  }

  play(sound: RestSound): void {
    const context = this.context;
    // Com o áudio suspenso, as notas se acumulariam e tocariam juntas na retomada.
    if (context?.state !== 'running') return;
    for (const { frequency, at, duration } of SOUNDS[sound]) {
      const start = context.currentTime + at;
      const oscillator = context.createOscillator();
      const gain = context.createGain();
      oscillator.frequency.value = frequency;
      gain.gain.setValueAtTime(0.0001, start);
      gain.gain.exponentialRampToValueAtTime(.4, start + .01);
      gain.gain.exponentialRampToValueAtTime(0.0001, start + duration);
      oscillator.connect(gain).connect(context.destination);
      oscillator.start(start);
      oscillator.stop(start + duration);
    }
  }

  ngOnDestroy(): void { void this.context?.close().catch(() => undefined); }
}

import { HttpClient } from '@angular/common/http';
import { computed, effect, signal, untracked } from '@angular/core';
import { Observable, Subscription, filter, map, takeUntil, tap } from 'rxjs';
import { toObservable } from '@angular/core/rxjs-interop';
import { AuthUser } from '../core/auth/auth.gateway';
import { AuthService } from '../core/auth/auth.service';

export class PartialSaveError extends Error {
  constructor() {
    super('Os dados foram salvos, mas não foi possível confirmar o status. Confira e tente novamente.');
  }
}

export class OwnedApiCollection<Response, Item extends { id: number }> {
  private readonly records = signal<Item[]>([]);
  private readonly owner = signal<string | number | null>(null);
  private request?: Subscription;
  private version = 0;
  private readonly userChanges: Observable<AuthUser | null>;
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly items = computed(() => this.owner() !== null && this.owner() === this.auth.user()?.id ? this.records() : []);

  constructor(
    private readonly http: HttpClient,
    private readonly auth: AuthService,
    private readonly listUrl: string,
    private readonly convert: (response: Response) => Item,
  ) {
    this.userChanges = toObservable(this.auth.user);
    const userId = computed(() => this.auth.user()?.id ?? null);
    effect(onCleanup => {
      const owner = userId();
      this.version++;
      this.owner.set(owner);
      this.records.set([]);
      this.error.set(null);
      this.loading.set(false);
      if (owner !== null) untracked(() => this.reload());
      onCleanup(() => this.request?.unsubscribe());
    });
  }

  reload(): void {
    this.request?.unsubscribe();
    const owner = this.auth.user()?.id;
    if (owner === undefined || owner !== this.owner()) return;
    const version = this.version;
    this.loading.set(true);
    this.error.set(null);
    this.request = this.http.get<Response[]>(this.listUrl).subscribe({
      next: responses => {
        if (!this.isCurrent(owner, version)) return;
        this.records.set(responses.map(this.convert));
        this.loading.set(false);
      },
      error: () => {
        if (!this.isCurrent(owner, version)) return;
        this.loading.set(false);
        this.error.set('Não foi possível carregar os dados. Tente novamente.');
      },
    });
  }

  write(request: Observable<Response>): Observable<Item> {
    const owner = this.auth.user()?.id;
    const version = this.version;
    return request.pipe(
      takeUntil(this.userChanges.pipe(filter(user => user?.id !== owner))),
      filter(() => owner !== undefined && this.isCurrent(owner, version)),
      map(this.convert),
      tap(item => {
        if (owner === undefined || !this.isCurrent(owner, version)) return;
        this.request?.unsubscribe();
        this.loading.set(false);
        this.records.update(records => records.some(record => record.id === item.id)
          ? records.map(record => record.id === item.id ? item : record)
          : [...records, item]);
      }),
    );
  }

  private isCurrent(owner: string | number, version: number): boolean {
    return this.version === version && this.owner() === owner && this.auth.user()?.id === owner;
  }
}

import { Injectable } from '@angular/core';

interface GoogleAccounts {
  id: {
    initialize(config: { client_id: string; nonce: string; callback: (response: { credential: string }) => void }): void;
    renderButton(element: HTMLElement, options: { theme: string; size: string; text: string; width: number }): void;
  };
}

declare global {
  interface Window { google?: { accounts: GoogleAccounts }; }
}

@Injectable({ providedIn: 'root' })
export class GoogleIdentityService {
  private loading?: Promise<GoogleAccounts>;

  load(): Promise<GoogleAccounts> {
    if (window.google) return Promise.resolve(window.google.accounts);
    if (this.loading) return this.loading;
    const loading = new Promise<GoogleAccounts>((resolve, reject) => {
      const script = document.createElement('script');
      script.src = 'https://accounts.google.com/gsi/client';
      script.async = true;
      script.onload = () => window.google ? resolve(window.google.accounts) : reject(new Error('Google não carregou.'));
      script.onerror = () => reject(new Error('Não foi possível carregar o Google.'));
      document.head.appendChild(script);
    }).catch(error => {
      this.loading = undefined;
      throw error;
    });
    this.loading = loading;
    return loading;
  }
}

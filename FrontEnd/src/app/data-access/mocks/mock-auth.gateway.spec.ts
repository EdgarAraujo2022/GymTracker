import { firstValueFrom } from 'rxjs';
import { MockAuthGateway } from './mock-auth.gateway';

describe('MockAuthGateway', () => {
  it('mantém a conta criada pendente e não permite login', async () => {
    const gateway = new MockAuthGateway();
    const account = { name: 'Pessoa', email: 'pessoa@example.com', password: 'teste', termsAccepted: true, termsVersion: 'mock-1', privacyPolicyVersion: 'mock-1' };
    expect(await firstValueFrom(gateway.register(account))).toBe('created');
    expect(await firstValueFrom(gateway.login(account.email, account.password))).toBeNull();
  });

  it('identifica e-mails duplicados ignorando espaços e maiúsculas', async () => {
    const gateway = new MockAuthGateway();
    await firstValueFrom(gateway.register({ name: 'Pessoa', email: 'pessoa@example.com', password: 'teste', termsAccepted: true, termsVersion: 'mock-1', privacyPolicyVersion: 'mock-1' }));
    expect(await firstValueFrom(gateway.register({ name: 'Outra', email: ' PESSOA@example.com ', password: 'teste', termsAccepted: true, termsVersion: 'mock-1', privacyPolicyVersion: 'mock-1' }))).toBe('email-taken');
    expect(await firstValueFrom(gateway.register({ name: 'Outra', email: 'TESTE@workouttracker.local', password: 'teste', termsAccepted: true, termsVersion: 'mock-1', privacyPolicyVersion: 'mock-1' }))).toBe('email-taken');
  });
});
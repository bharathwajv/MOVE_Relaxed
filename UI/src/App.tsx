import { useEffect, useState } from 'react';
import { StoreProvider } from './store';
import Shell from './components/Shell';
import Login from './components/Login';
import Onboarding from './components/Onboarding';
import Dashboard from './components/Dashboard';
import Clients from './components/Clients';
import Quotations from './components/Quotations';
import SchedulerView from './components/SchedulerView';
import Jobs from './components/Jobs';
import Admin from './components/Admin';

type Screen = 'login' | 'onboarding' | 'app';

function AppInner() {
  const [screen, setScreen] = useState<Screen>('login');
  const [tab, setTab] = useState('Dashboard');
  const [preselectClientId, setPreselectClientId] = useState<string | null>(null);

  useEffect(() => {
    const handler = (e: Event) => {
      const clientId = (e as CustomEvent<string | undefined>).detail;
      setPreselectClientId(clientId || null);
      setTab('Quotations');
      setScreen('app');
    };
    window.addEventListener('goto-quotation', handler);
    return () => window.removeEventListener('goto-quotation', handler);
  }, []);

  if (screen === 'login') {
    return <Login onLogin={() => setScreen('app')} onRegister={() => setScreen('onboarding')} />;
  }
  if (screen === 'onboarding') {
    return (
      <Onboarding
        onDone={() => setScreen('app')}
        onBack={() => setScreen('login')}
      />
    );
  }
  return (
    <Shell tab={tab} onNavigate={setTab} onLogout={() => setScreen('login')}>
      {tab === 'Dashboard' && <Dashboard onNavigate={setTab} />}
      {tab === 'Clients' && <Clients />}
      {tab === 'Quotations' && (
        <Quotations
          initialClientId={preselectClientId}
          onConsumeInitialClient={() => setPreselectClientId(null)}
        />
      )}
      {tab === 'Scheduler' && (
        <SchedulerView onNewQuotation={() => setTab('Quotations')} />
      )}
      {tab === 'Jobs' && <Jobs />}
      {tab === 'Admin' && <Admin />}
    </Shell>
  );
}

export default function App() {
  return (
    <StoreProvider>
      <AppInner />
    </StoreProvider>
  );
}

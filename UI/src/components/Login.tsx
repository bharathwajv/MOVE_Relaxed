import { useState } from 'react';
import { Button, TextInput } from './ui';
import { AuthLayout } from './AuthLayout';

interface Props {
  onLogin: () => void;
  onRegister: () => void;
}

export default function Login({ onLogin, onRegister }: Props) {
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [remember, setRemember] = useState(true);
  const [error, setError] = useState('');

  const submit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!/^\S+@\S+\.\S+$/.test(email) || password.length < 6) {
      setError('Enter a valid email and password (min 6 characters).');
      return;
    }
    setError('');
    onLogin();
  };

  return (
    <AuthLayout
      title={
        <>
          Hello,
          <br />
          Welcome Back
        </>
      }
      subtitle="Hey, welcome back to your MoveRelaxed workspace."
      footer={
        <>
          Don&apos;t have an account?{' '}
          <button
            type="button"
            onClick={onRegister}
            className="font-semibold text-primary hover:underline"
          >
            Sign Up
          </button>
        </>
      }
    >
      <form onSubmit={submit} className="space-y-4">
        <TextInput
          type="email"
          value={email}
          onChange={(e) => setEmail(e.target.value)}
          placeholder="you@company.com"
          aria-label="Email"
          className="h-11 rounded-lg px-4"
        />
        <TextInput
          type="password"
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          placeholder="••••••••••"
          aria-label="Password"
          className="h-11 rounded-lg px-4"
        />

        {error && <p className="text-xs text-destructive">{error}</p>}

        <div className="flex items-center justify-between text-xs">
          <label className="inline-flex cursor-pointer items-center gap-2 text-muted-foreground">
            <input
              type="checkbox"
              checked={remember}
              onChange={(e) => setRemember(e.target.checked)}
              className="h-4 w-4 rounded border-input text-primary accent-primary focus:ring-ring"
            />
            <span>Remember me</span>
          </label>
          <button
            type="button"
            className="text-muted-foreground transition-colors hover:text-foreground"
          >
            Forgot Password?
          </button>
        </div>

        <Button type="submit" size="lg" className="mt-2 h-11 rounded-lg px-8">
          Sign In
        </Button>
      </form>
    </AuthLayout>
  );
}

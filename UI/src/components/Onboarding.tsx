import { useState } from 'react';
import { Button, Field, TextInput } from './ui';
import { Truck } from 'lucide-react';

interface Props {
  onDone: (companyName: string) => void;
  onBack: () => void;
}

const initial = {
  companyName: '',
  ownerName: '',
  phone: '',
  email: '',
  password: '',
  address: '',
  city: '',
  state: '',
  pincode: '',
};

export default function Onboarding({ onDone, onBack }: Props) {
  const [form, setForm] = useState(initial);
  const [errors, setErrors] = useState<Record<string, string>>({});
  const set = (k: keyof typeof initial) => (e: React.ChangeEvent<HTMLInputElement>) =>
    setForm((f) => ({ ...f, [k]: e.target.value }));

  const submit = (e: React.FormEvent) => {
    e.preventDefault();
    const errs: Record<string, string> = {};
    if (!form.companyName.trim()) errs.companyName = 'Company name is required';
    if (!form.ownerName.trim()) errs.ownerName = 'Owner name is required';
    if (!/^[0-9+\-\s]{10,15}$/.test(form.phone.trim())) errs.phone = 'Enter a valid phone number';
    if (!/^\S+@\S+\.\S+$/.test(form.email.trim())) errs.email = 'Enter a valid email';
    if (form.password.length < 6) errs.password = 'Minimum 6 characters';
    setErrors(errs);
    if (Object.keys(errs).length === 0) onDone(form.companyName);
  };

  return (
    <div className="flex min-h-screen">
      <div className="hidden w-1/2 flex-col justify-between bg-primary p-12 text-white lg:flex">
        <div className="flex items-center gap-3">
          <Truck className="h-8 w-8" />
          <span className="text-xl font-semibold">MoveRelaxed</span>
        </div>
        <div>
          <h1 className="text-3xl font-semibold leading-tight">
            Run your packers & movers business like clockwork.
          </h1>
          <p className="mt-4 text-teal-200">
            Quotations with automatic CFT and vehicle suggestions, professional PDFs, job tracking
            and payments — all in one place.
          </p>
        </div>
        <p className="text-xs text-teal-300">© 2026 MoveRelaxed. All rights reserved.</p>
      </div>
      <div className="flex w-full items-center justify-center bg-muted px-4 py-10 lg:w-1/2">
        <form onSubmit={submit} className="w-full max-w-md">
          <h2 className="text-2xl font-semibold text-foreground">Register your company</h2>
          <p className="mt-1 text-sm text-muted-foreground">
            Set up your account in a minute. You can fine-tune everything later.
          </p>
          <div className="mt-6 space-y-4">
            <Field label="Company name" required error={errors.companyName}>
              <TextInput value={form.companyName} onChange={set('companyName')} placeholder="Acme Packers & Movers" />
            </Field>
            <div className="grid grid-cols-2 gap-4">
              <Field label="Owner name" required error={errors.ownerName}>
                <TextInput value={form.ownerName} onChange={set('ownerName')} placeholder="Your name" />
              </Field>
              <Field label="Phone" required error={errors.phone}>
                <TextInput value={form.phone} onChange={set('phone')} placeholder="+91 98400 00000" />
              </Field>
            </div>
            <div className="grid grid-cols-2 gap-4">
              <Field label="Email" required error={errors.email}>
                <TextInput type="email" value={form.email} onChange={set('email')} placeholder="you@company.com" />
              </Field>
              <Field label="Password" required error={errors.password}>
                <TextInput type="password" value={form.password} onChange={set('password')} placeholder="••••••" />
              </Field>
            </div>
            <Field label="Address">
              <TextInput value={form.address} onChange={set('address')} placeholder="Street / area" />
            </Field>
            <div className="grid grid-cols-3 gap-4">
              <Field label="City">
                <TextInput value={form.city} onChange={set('city')} />
              </Field>
              <Field label="State">
                <TextInput value={form.state} onChange={set('state')} />
              </Field>
              <Field label="Pincode">
                <TextInput value={form.pincode} onChange={set('pincode')} />
              </Field>
            </div>
          </div>
          <Button type="submit" className="mt-6 w-full">
            Create account
          </Button>
          <p className="mt-4 text-center text-sm text-muted-foreground">
            Already registered?{' '}
            <button type="button" onClick={onBack} className="font-medium text-primary hover:underline">
              Sign in
            </button>
          </p>
        </form>
      </div>
    </div>
  );
}

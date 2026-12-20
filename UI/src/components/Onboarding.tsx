import { useState } from 'react';
import { Button, Field, TextInput } from './ui';
import { AuthLayout } from './AuthLayout';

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
    <AuthLayout
      title="Create Account"
      subtitle="Set up your packers & movers workspace in a minute."
      footer={
        <>
          Already registered?{' '}
          <button
            type="button"
            onClick={onBack}
            className="font-semibold text-primary hover:underline"
          >
            Sign In
          </button>
        </>
      }
    >
      <form onSubmit={submit} className="space-y-3.5">
        <Field label="Company name" required error={errors.companyName}>
          <TextInput value={form.companyName} onChange={set('companyName')} placeholder="Acme Packers & Movers" />
        </Field>
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <Field label="Owner name" required error={errors.ownerName}>
            <TextInput value={form.ownerName} onChange={set('ownerName')} placeholder="Your name" />
          </Field>
          <Field label="Phone" required error={errors.phone}>
            <TextInput value={form.phone} onChange={set('phone')} placeholder="+91 98400 00000" />
          </Field>
        </div>
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <Field label="Email" required error={errors.email}>
            <TextInput type="email" value={form.email} onChange={set('email')} placeholder="you@company.com" />
          </Field>
          <Field label="Password" required error={errors.password}>
            <TextInput type="password" value={form.password} onChange={set('password')} placeholder="Min 6 chars" />
          </Field>
        </div>
        <Field label="Address">
          <TextInput value={form.address} onChange={set('address')} placeholder="Street / area" />
        </Field>
        <div className="grid grid-cols-3 gap-3">
          <Field label="City">
            <TextInput value={form.city} onChange={set('city')} placeholder="City" />
          </Field>
          <Field label="State">
            <TextInput value={form.state} onChange={set('state')} placeholder="State" />
          </Field>
          <Field label="Pincode">
            <TextInput value={form.pincode} onChange={set('pincode')} placeholder="600040" />
          </Field>
        </div>

        <Button type="submit" size="lg" className="mt-2 h-11 rounded-lg px-8">
          Create Account
        </Button>
      </form>
    </AuthLayout>
  );
}

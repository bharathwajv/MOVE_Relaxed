import type { ReactNode } from 'react';
import { Image as ImageIcon, Truck } from 'lucide-react';

/**
 * Replace this URL (or place an image in `UI/public/auth-banner.png` and set '/auth-banner.png')
 * to display your custom artwork inside the right panel of Login & Register.
 */
export const AUTH_ILLUSTRATION_URL = '';

export function AuthLayout({
  title,
  subtitle,
  children,
  footer,
}: {
  title: ReactNode;
  subtitle: string;
  children: ReactNode;
  footer: ReactNode;
}) {
  return (
    <div className="flex min-h-screen items-center justify-center bg-muted/80 p-4 sm:p-6 lg:p-8">
      <div className="grid w-full max-w-5xl grid-cols-1 overflow-hidden rounded-3xl border border-border bg-card shadow-xl lg:min-h-[620px] lg:grid-cols-2">
        {/* Left Form Column */}
        <div className="flex flex-col justify-between p-6 sm:p-10 lg:px-14 lg:py-10">
          {/* Brand Mark */}
          <div className="flex items-center gap-2.5">
            <span className="flex h-7 w-7 items-center justify-center rounded-lg bg-primary text-primary-foreground shadow-sm">
              <Truck className="h-4 w-4" />
            </span>
            <span className="text-sm font-semibold tracking-tight text-foreground">
              MoveRelaxed
            </span>
          </div>

          {/* Main Form Area */}
          <div className="my-8 w-full max-w-sm lg:my-6">
            <h1 className="text-3xl font-bold leading-tight tracking-tight text-foreground sm:text-4xl">
              {title}
            </h1>
            <p className="mt-2.5 text-sm text-muted-foreground">{subtitle}</p>
            <div className="mt-7">{children}</div>
          </div>

          {/* Footer Link */}
          <div className="text-xs text-muted-foreground">{footer}</div>
        </div>

        {/* Right Illustration / Image Placeholder Column */}
        <div className="hidden p-3 lg:block">
          {AUTH_ILLUSTRATION_URL ? (
            <img
              src={AUTH_ILLUSTRATION_URL}
              alt="MoveRelaxed"
              className="h-full w-full rounded-2xl object-cover"
            />
          ) : (
            <div className="relative flex h-full w-full flex-col items-center justify-center overflow-hidden rounded-2xl bg-gradient-to-br from-primary/80 via-primary to-primary/60 p-8 text-primary-foreground">
              {/* Soft decorative clouds / orbs mirroring reference composition */}
              <div className="pointer-events-none absolute -left-10 top-12 h-24 w-44 rounded-full bg-white/15 blur-[1px]" />
              <div className="pointer-events-none absolute -right-8 top-6 h-28 w-52 rounded-full bg-white/20 blur-[1px]" />
              <div className="pointer-events-none absolute -bottom-10 left-6 h-28 w-56 rounded-full bg-white/15 blur-[1px]" />
              <div className="pointer-events-none absolute bottom-14 -right-10 h-20 w-40 rounded-full bg-white/20 blur-[1px]" />

              {/* Center Placeholder Card */}
              <div className="relative z-10 flex flex-col items-center rounded-2xl border border-white/25 bg-white/15 px-8 py-10 text-center backdrop-blur-md">
                <div className="flex h-14 w-14 items-center justify-center rounded-2xl bg-white/20 shadow-inner">
                  <ImageIcon className="h-7 w-7 text-white" />
                </div>
                <p className="mt-4 text-sm font-semibold tracking-tight text-white">
                  Illustration Placeholder
                </p>
                <p className="mt-1.5 max-w-[220px] text-xs leading-relaxed text-white/80">
                  Set <code className="rounded bg-black/20 px-1 py-0.5 font-mono text-[11px]">AUTH_ILLUSTRATION_URL</code> in{' '}
                  <span className="font-medium text-white">AuthLayout.tsx</span> to display your image here.
                </p>
              </div>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}

import type { ReactElement } from 'react';
import { init, renderDocument } from '@formepdf/core/worker';
import type { FontRegistration } from '@formepdf/react';
import formeWasmUrl from '@formepdf/core/pkg-web/forme_bg.wasm?url';

import { corporateTheme } from '@/lib/pdf-themes/corporate';
import { forestTheme } from '@/lib/pdf-themes/forest';
import { minimalTheme } from '@/lib/pdf-themes/minimal';
import { modernTheme } from '@/lib/pdf-themes/modern';
import { defaultPrimitives } from '@/lib/pdf-themes/primitives';
import { professionalTheme } from '@/lib/pdf-themes/professional';
import type { PdfThemeId } from '@/types';
import type { PdfcnTheme } from '@/types/pdf-themes';

export const PDF_FONT_FAMILY = 'NotoSans';

const pdfCompactPrimitives = {
  ...defaultPrimitives,
  spacing: {
    ...defaultPrimitives.spacing,
    0.5: 1.5,
    1: 2.5,
    2: 5,
    3: 7,
    4: 10,
    5: 12,
    6: 16,
    8: 20,
    10: 28,
    12: 34,
  },
  typography: {
    xs: 7.5,
    sm: 8,
    base: 9,
    lg: 11,
    xl: 13,
    '2xl': 16,
    '3xl': 19,
  },
};

const moveRelaxedTealTheme: PdfcnTheme = {
  ...modernTheme,
  name: 'teal',
  colors: {
    ...modernTheme.colors,
    primary: '#0f766e',
    primaryForeground: '#ffffff',
    accent: '#0d9488',
    muted: '#f0fdfa',
    mutedForeground: '#475569',
    border: '#cbd5e1',
    foreground: '#0f172a',
    info: '#0284c7',
    success: '#15803d',
    warning: '#b45309',
    destructive: '#be123c',
  },
  primitives: pdfCompactPrimitives,
  spacing: {
    componentGap: 6,
    page: {
      marginBottom: 34,
      marginLeft: 32,
      marginRight: 32,
      marginTop: 24,
    },
    paragraphGap: 4,
    sectionGap: 8,
  },
  typography: {
    body: {
      fontFamily: PDF_FONT_FAMILY,
      fontSize: 8.5,
      lineHeight: 1.32,
    },
    heading: {
      fontFamily: PDF_FONT_FAMILY,
      fontSize: {
        h1: 18,
        h2: 14,
        h3: 11.5,
        h4: 9.5,
        h5: 8.5,
        h6: 7.5,
      },
      fontWeight: 700,
      lineHeight: 1.2,
    },
  },
};

function normalizeThemeForPdf(theme: PdfcnTheme, id: PdfThemeId): PdfcnTheme {
  return {
    ...theme,
    name: id,
    primitives: pdfCompactPrimitives,
    spacing: {
      componentGap: 6,
      page: {
        marginBottom: 34,
        marginLeft: 32,
        marginRight: 32,
        marginTop: 24,
      },
      paragraphGap: 4,
      sectionGap: 8,
    },
    typography: {
      body: {
        fontFamily: PDF_FONT_FAMILY,
        fontSize: 8.5,
        lineHeight: 1.32,
      },
      heading: {
        fontFamily: PDF_FONT_FAMILY,
        fontSize: {
          h1: 18,
          h2: 14,
          h3: 11.5,
          h4: 9.5,
          h5: 8.5,
          h6: 7.5,
        },
        fontWeight: 700,
        lineHeight: 1.2,
      },
    },
  };
}

export interface PdfThemeOption {
  id: PdfThemeId;
  label: string;
  swatch: string;
  description: string;
  theme: PdfcnTheme;
}

export const PDF_THEME_OPTIONS: PdfThemeOption[] = [
  {
    id: 'teal',
    label: 'MoveRelaxed Teal',
    swatch: '#0f766e',
    description: 'Brand teal header with crisp slate typography',
    theme: moveRelaxedTealTheme,
  },
  {
    id: 'professional',
    label: 'Professional',
    swatch: '#18181b',
    description: 'Classic zinc palette with formal blue accents',
    theme: normalizeThemeForPdf(professionalTheme, 'professional'),
  },
  {
    id: 'modern',
    label: 'Modern',
    swatch: '#334155',
    description: 'Cool slate layout with subtle indigo highlights',
    theme: normalizeThemeForPdf(modernTheme, 'modern'),
  },
  {
    id: 'corporate',
    label: 'Corporate',
    swatch: '#1e3a8a',
    description: 'Executive navy styling for B2B proposals',
    theme: normalizeThemeForPdf(corporateTheme, 'corporate'),
  },
  {
    id: 'forest',
    label: 'Forest',
    swatch: '#15803d',
    description: 'Natural green tones with clean contrast',
    theme: normalizeThemeForPdf(forestTheme, 'forest'),
  },
  {
    id: 'minimal',
    label: 'Minimal',
    swatch: '#52525b',
    description: 'Ultra-clean monochrome letter styling',
    theme: normalizeThemeForPdf(minimalTheme, 'minimal'),
  },
];

export function getPdfTheme(id: PdfThemeId): PdfcnTheme {
  return PDF_THEME_OPTIONS.find((opt) => opt.id === id)?.theme ?? moveRelaxedTealTheme;
}

let engineInitPromise: Promise<void> | null = null;
let cachedFontBytes: { regular: Uint8Array; bold: Uint8Array } | null = null;

async function ensureWasmReady(): Promise<void> {
  if (!engineInitPromise) {
    engineInitPromise = init(formeWasmUrl);
  }
  await engineInitPromise;
}

async function fetchFontBytes(url: string): Promise<Uint8Array> {
  const res = await fetch(url);
  if (!res.ok) {
    throw new Error(`Failed to load PDF font ${url} (${res.status})`);
  }
  return new Uint8Array(await res.arrayBuffer());
}

/**
 * Loads Noto Sans Regular & Bold once so Indian Rupee (₹) and bullets render crisply
 * across every PDF viewer. Returns fresh registration objects per render call.
 */
export async function loadPdfFonts(): Promise<FontRegistration[]> {
  if (!cachedFontBytes) {
    const [regular, bold] = await Promise.all([
      fetchFontBytes('/fonts/NotoSans-Regular.ttf'),
      fetchFontBytes('/fonts/NotoSans-Bold.ttf'),
    ]);
    cachedFontBytes = { regular, bold };
  }
  return [
    { family: PDF_FONT_FAMILY, src: cachedFontBytes.regular, fontWeight: 400, fontStyle: 'normal' },
    { family: PDF_FONT_FAMILY, src: cachedFontBytes.regular, fontWeight: 500, fontStyle: 'normal' },
    { family: PDF_FONT_FAMILY, src: cachedFontBytes.bold, fontWeight: 600, fontStyle: 'normal' },
    { family: PDF_FONT_FAMILY, src: cachedFontBytes.bold, fontWeight: 700, fontStyle: 'normal' },
  ];
}

export async function renderPdfElement(element: ReactElement): Promise<{ bytes: Uint8Array; durationMs: number }> {
  const start = performance.now();
  await ensureWasmReady();
  const bytes = await renderDocument(element);
  return { bytes, durationMs: Math.round(performance.now() - start) };
}

export function sanitizeFilename(name: string): string {
  return name.replace(/[^a-zA-Z0-9._-]+/g, '-').replace(/-+/g, '-').replace(/^-|-$/g, '');
}

export function downloadPdfBytes(bytes: Uint8Array, filename: string): void {
  const blob = new Blob([bytes], { type: 'application/pdf' });
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = filename.endsWith('.pdf') ? filename : `${filename}.pdf`;
  document.body.appendChild(link);
  link.click();
  document.body.removeChild(link);
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}

export function printPdfUrl(blobUrl: string): void {
  const frame = document.createElement('iframe');
  frame.style.position = 'fixed';
  frame.style.right = '0';
  frame.style.bottom = '0';
  frame.style.width = '0';
  frame.style.height = '0';
  frame.style.border = '0';
  frame.src = blobUrl;
  frame.onload = () => {
    try {
      frame.contentWindow?.focus();
      frame.contentWindow?.print();
    } catch {
      window.open(blobUrl, '_blank', 'noopener,noreferrer');
    }
    setTimeout(() => frame.remove(), 60_000);
  };
  document.body.appendChild(frame);
}

export function formatFileSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${Math.round(bytes / 1024)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

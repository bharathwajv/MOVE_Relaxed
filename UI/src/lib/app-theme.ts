import type { AppThemeId, AppThemeRadius, AppThemeSettings } from '@/types';

export interface AppThemePreset {
  id: AppThemeId;
  label: string;
  description: string;
  swatch: string;
  sidebarSwatch: string;
}

export const APP_THEME_PRESETS: AppThemePreset[] = [
  {
    id: 'teal',
    label: 'MoveRelaxed Teal',
    description: 'Clean brand teal with crisp slate surfaces',
    swatch: '#0f766e',
    sidebarSwatch: '#134e4a',
  },
  {
    id: 'blue',
    label: 'Corporate Blue',
    description: 'Professional navy-blue palette for enterprise ops',
    swatch: '#1d4ed8',
    sidebarSwatch: '#1e3a8a',
  },
  {
    id: 'emerald',
    label: 'Forest Emerald',
    description: 'Grounded deep green with high readability',
    swatch: '#047857',
    sidebarSwatch: '#064e3b',
  },
  {
    id: 'violet',
    label: 'Modern Indigo',
    description: 'Contemporary indigo-violet accents',
    swatch: '#6d28d9',
    sidebarSwatch: '#3b0764',
  },
  {
    id: 'amber',
    label: 'Warm Amber',
    description: 'Energetic logistics amber-orange accent',
    swatch: '#b45309',
    sidebarSwatch: '#451a03',
  },
  {
    id: 'slate',
    label: 'Classic Slate',
    description: 'Minimal monochrome charcoal theme',
    swatch: '#0f172a',
    sidebarSwatch: '#0f172a',
  },
];

export const APP_RADIUS_OPTIONS: { id: AppThemeRadius; label: string; css: string }[] = [
  { id: '0.25rem', label: 'Sharp', css: '0.25rem' },
  { id: '0.5rem', label: 'Rounded', css: '0.5rem' },
  { id: '0.75rem', label: 'Soft', css: '0.75rem' },
  { id: '1rem', label: 'Pill', css: '1rem' },
];

export const DEFAULT_APP_THEME: AppThemeSettings = {
  preset: 'teal',
  mode: 'light',
  radius: '0.5rem',
};

const STORAGE_KEY = 'moverelaxed_theme_settings';

export function loadSavedAppTheme(): AppThemeSettings {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return DEFAULT_APP_THEME;
    const parsed = JSON.parse(raw) as Partial<AppThemeSettings>;
    return {
      preset: parsed.preset && APP_THEME_PRESETS.some((p) => p.id === parsed.preset) ? parsed.preset : 'teal',
      mode: parsed.mode === 'dark' ? 'dark' : 'light',
      radius: parsed.radius && APP_RADIUS_OPTIONS.some((r) => r.id === parsed.radius) ? parsed.radius : '0.5rem',
    };
  } catch {
    return DEFAULT_APP_THEME;
  }
}

export function applyAppTheme(settings: AppThemeSettings): void {
  if (typeof document === 'undefined') return;
  const root = document.documentElement;
  root.setAttribute('data-theme', settings.preset);
  root.classList.toggle('dark', settings.mode === 'dark');
  root.style.setProperty('--radius', settings.radius);
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(settings));
  } catch {
    // ignore storage quota errors
  }
}

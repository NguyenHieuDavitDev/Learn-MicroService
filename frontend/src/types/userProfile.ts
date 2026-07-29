export type Gender = 0 | 1 | 2 | 3;
export type MaritalStatus = 0 | 1 | 2 | 3 | 4;

export interface UserProfile {
  id: string;
  userId: string;
  username?: string | null;
  fullName: string;
  dateOfBirth?: string | null;
  gender: Gender;
  identityNumber?: string | null;
  identityIssuedDate?: string | null;
  identityIssuedPlace?: string | null;
  phoneNumber?: string | null;
  email?: string | null;
  address?: string | null;
  provinceCode?: string | null;
  wardCode?: string | null;
  nationality?: string | null;
  ethnicity?: string | null;
  religion?: string | null;
  maritalStatus: MaritalStatus;
  avatarUrl?: string | null;
  cvLayoutJson?: string | null;
  cvContentJson?: string | null;
  createdAt: string;
  updatedAt?: string | null;
}

export interface UpsertUserProfileRequest {
  fullName: string;
  dateOfBirth?: string | null;
  gender?: Gender;
  identityNumber?: string | null;
  identityIssuedDate?: string | null;
  identityIssuedPlace?: string | null;
  phoneNumber?: string | null;
  email?: string | null;
  address?: string | null;
  provinceCode?: string | null;
  wardCode?: string | null;
  nationality?: string | null;
  ethnicity?: string | null;
  religion?: string | null;
  maritalStatus?: MaritalStatus;
  avatarUrl?: string | null;
  cvLayoutJson?: string | null;
  cvContentJson?: string | null;
}

export interface CvSkill {
  name: string;
  level: number;
}

export interface CvEntry {
  title: string;
  org: string;
  period: string;
  bullets: string[];
}

export interface CvContent {
  jobTitle: string;
  objective: string;
  skills: CvSkill[];
  interests: string[];
  education: CvEntry[];
  experience: CvEntry[];
}

export type CvSidebarSection = 'objective' | 'skills' | 'interests';
export type CvMainSection =
  | 'education'
  | 'experience'
  | 'experiences'
  | 'contracts'
  | 'insurance'
  | 'certificates'
  | 'research'
  | 'identity';

export interface CvTheme {
  /** Nền cột trái */
  sidebarBg: string;
  /** Màu nhấn: icon, thanh kỹ năng, hover */
  accent: string;
  /** Tên trên sidebar */
  sidebarName: string;
  /** Đoạn văn / chữ thường cột trái */
  sidebarText: string;
  /** Chữ phụ / placeholder cột trái */
  sidebarMuted: string;
  /** Nền cột phải */
  mainBg: string;
  /** Tiêu đề mục / tiêu đề entry */
  heading: string;
  /** Đoạn văn, bullet, nội dung cột phải */
  bodyText: string;
  /** Chữ phụ: thời gian, gợi ý trống */
  mutedText: string;
}

export interface CvLayout {
  sidebar: CvSidebarSection[];
  main: CvMainSection[];
  theme: CvTheme;
}

export const DEFAULT_CV_THEME: CvTheme = {
  sidebarBg: '#1a2b3c',
  accent: '#4a90e2',
  sidebarName: '#ffffff',
  sidebarText: '#e2e8f0',
  sidebarMuted: '#94a3b8',
  mainBg: '#ffffff',
  heading: '#1a2b3c',
  bodyText: '#475569',
  mutedText: '#64748b',
};

function themeOf(
  sidebarBg: string,
  accent: string,
  heading: string,
  sidebarText: string,
  extras?: Partial<CvTheme>,
): CvTheme {
  return {
    ...DEFAULT_CV_THEME,
    sidebarBg,
    accent,
    heading,
    sidebarText,
    ...extras,
  };
}

export const CV_THEME_PRESETS: { id: string; label: string; theme: CvTheme }[] = [
  { id: 'navy', label: 'Navy', theme: themeOf('#1a2b3c', '#4a90e2', '#1a2b3c', '#e2e8f0') },
  { id: 'forest', label: 'Rừng', theme: themeOf('#1b4332', '#40916c', '#1b4332', '#d8f3dc', { sidebarMuted: '#95d5b2', bodyText: '#2d6a4f' }) },
  { id: 'wine', label: 'Đỏ rượu', theme: themeOf('#4a1520', '#c45c6a', '#3d1219', '#fce8ec', { sidebarMuted: '#e8a0a8', bodyText: '#6b2d35' }) },
  { id: 'slate', label: 'Xám', theme: themeOf('#334155', '#64748b', '#0f172a', '#e2e8f0') },
  { id: 'indigo', label: 'Indigo', theme: themeOf('#1e1b4b', '#818cf8', '#312e81', '#e0e7ff', { sidebarMuted: '#a5b4fc', bodyText: '#4338ca' }) },
  { id: 'teal', label: 'Teal', theme: themeOf('#134e4a', '#2dd4bf', '#115e59', '#ccfbf1', { sidebarMuted: '#5eead4', bodyText: '#0f766e' }) },
  { id: 'amber', label: 'Hổ phách', theme: themeOf('#451a03', '#f59e0b', '#78350f', '#fef3c7', { sidebarMuted: '#fcd34d', bodyText: '#92400e' }) },
  { id: 'rose', label: 'Hồng', theme: themeOf('#4c0519', '#fb7185', '#9f1239', '#ffe4e6', { sidebarMuted: '#fda4af', bodyText: '#be123c' }) },
];

export const DEFAULT_CV_CONTENT: CvContent = {
  jobTitle: '',
  objective: '',
  skills: [],
  interests: [],
  education: [],
  experience: [],
};

export const DEFAULT_CV_LAYOUT: CvLayout = {
  sidebar: ['objective', 'skills', 'interests'],
  main: ['education', 'experiences', 'contracts', 'insurance', 'certificates', 'research', 'identity'],
  theme: { ...DEFAULT_CV_THEME },
};

const HEX_RE = /^#([0-9a-fA-F]{3}|[0-9a-fA-F]{6})$/;

export function normalizeHexColor(value: unknown, fallback: string): string {
  if (typeof value !== 'string') return fallback;
  const v = value.trim();
  if (!HEX_RE.test(v)) return fallback;
  if (v.length === 4) {
    const [, r, g, b] = v;
    return `#${r}${r}${g}${g}${b}${b}`.toLowerCase();
  }
  return v.toLowerCase();
}

export function parseCvTheme(raw?: Partial<CvTheme> | null): CvTheme {
  return {
    sidebarBg: normalizeHexColor(raw?.sidebarBg, DEFAULT_CV_THEME.sidebarBg),
    accent: normalizeHexColor(raw?.accent, DEFAULT_CV_THEME.accent),
    sidebarName: normalizeHexColor(raw?.sidebarName, DEFAULT_CV_THEME.sidebarName),
    sidebarText: normalizeHexColor(raw?.sidebarText, DEFAULT_CV_THEME.sidebarText),
    sidebarMuted: normalizeHexColor(raw?.sidebarMuted, DEFAULT_CV_THEME.sidebarMuted),
    mainBg: normalizeHexColor(raw?.mainBg, DEFAULT_CV_THEME.mainBg),
    heading: normalizeHexColor(raw?.heading, DEFAULT_CV_THEME.heading),
    bodyText: normalizeHexColor(raw?.bodyText, DEFAULT_CV_THEME.bodyText),
    mutedText: normalizeHexColor(raw?.mutedText, DEFAULT_CV_THEME.mutedText),
  };
}

export const CV_MAIN_SECTIONS: CvMainSection[] = [
  'education',
  'experience',
  'experiences',
  'contracts',
  'insurance',
  'certificates',
  'research',
  'identity',
];


export const GENDER_LABELS: Record<Gender, string> = {
  0: 'Chưa rõ',
  1: 'Nam',
  2: 'Nữ',
  3: 'Khác',
};

export const MARITAL_LABELS: Record<MaritalStatus, string> = {
  0: 'Chưa rõ',
  1: 'Độc thân',
  2: 'Đã kết hôn',
  3: 'Ly hôn',
  4: 'Góa',
};

export function parseCvContent(json?: string | null): CvContent {
  if (!json) return { ...DEFAULT_CV_CONTENT, skills: [], interests: [], education: [], experience: [] };
  try {
    const raw = JSON.parse(json) as Partial<CvContent>;
    return {
      jobTitle: raw.jobTitle ?? '',
      objective: raw.objective ?? '',
      skills: Array.isArray(raw.skills) ? raw.skills : [],
      interests: Array.isArray(raw.interests) ? raw.interests : [],
      education: Array.isArray(raw.education) ? raw.education : [],
      experience: Array.isArray(raw.experience) ? raw.experience : [],
    };
  } catch {
    return { ...DEFAULT_CV_CONTENT, skills: [], interests: [], education: [], experience: [] };
  }
}

export function parseCvLayout(json?: string | null): CvLayout {
  if (!json) {
    return {
      sidebar: [...DEFAULT_CV_LAYOUT.sidebar],
      main: [...DEFAULT_CV_LAYOUT.main],
      theme: { ...DEFAULT_CV_THEME },
    };
  }
  try {
    const raw = JSON.parse(json) as Partial<CvLayout>;
    const sidebarOk = (Array.isArray(raw.sidebar) ? raw.sidebar : [])
      .filter((x): x is CvSidebarSection => ['objective', 'skills', 'interests'].includes(x));
    const mainOk = (Array.isArray(raw.main) ? raw.main : [])
      .filter((x): x is CvMainSection => (CV_MAIN_SECTIONS as string[]).includes(x));
    return {
      sidebar: [
        ...sidebarOk,
        ...DEFAULT_CV_LAYOUT.sidebar.filter(s => !sidebarOk.includes(s)),
      ],
      main: [
        ...mainOk,
        ...DEFAULT_CV_LAYOUT.main.filter(s => !mainOk.includes(s)),
      ],
      theme: parseCvTheme(raw.theme),
    };
  } catch {
    return {
      sidebar: [...DEFAULT_CV_LAYOUT.sidebar],
      main: [...DEFAULT_CV_LAYOUT.main],
      theme: { ...DEFAULT_CV_THEME },
    };
  }
}

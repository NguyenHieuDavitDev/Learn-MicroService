import { useCallback, useEffect, useMemo, useRef, useState, type CSSProperties, type DragEvent, type MouseEvent } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faAward,
  faBirthdayCake,
  faBriefcase,
  faBusinessTime,
  faEnvelope,
  faFileContract,
  faFlask,
  faGripVertical,
  faIdCard,
  faLightbulb,
  faLocationDot,
  faPalette,
  faPenToSquare,
  faPhone,
  faPlus,
  faPrint,
  faRotateLeft,
  faShieldHalved,
  faTrashCan,
  faUser,
  faUsers,
} from '@fortawesome/free-solid-svg-icons';
import {
  CONTRACT_STATUS,
  contractsApi,
  type Contract,
  type CreateContractRequest,
} from '../services/contractsApi';
import { typesApi, type CatalogType } from '../services/typesApi';
import { resolveMediaUrl } from '../services/apiClient';
import { userProfilesApi } from '../services/userProfilesApi';
import type {
  CvContent,
  CvEntry,
  CvLayout,
  CvMainSection,
  CvSidebarSection,
  CvTheme,
  Gender,
  UserProfile,
} from '../types/userProfile';
import {
  CV_THEME_PRESETS,
  DEFAULT_CV_THEME,
  GENDER_LABELS,
  parseCvContent,
  parseCvLayout,
  parseCvTheme,
} from '../types/userProfile';
import {
  LinkedHrPreview,
  ProfileLinkedRecordsModals,
  useProfileLinkedRecords,
  type LinkedHrKind,
} from './ProfileLinkedRecords';
import { ConfirmDialog } from './ui/ConfirmDialog';
import { Modal } from './ui/Modal';

function formatMoney(n: number) {
  return n.toLocaleString('vi-VN', { maximumFractionDigits: 0 }) + ' đ';
}

function formatDate(d?: string | null) {
  if (!d) return '—';
  const [y, m, day] = d.slice(0, 10).split('-');
  if (!y || !m || !day) return d;
  return `${day}/${m}/${y}`;
}

const emptyEntry = (): CvEntry => ({ title: '', org: '', period: '', bullets: [''] });

const todayIso = () => new Date().toISOString().slice(0, 10);

type Props = {
  profile: UserProfile;
  canEditLayout: boolean;
  /** Admin: kéo-thả HĐ từ pool */
  canAssignContracts: boolean;
  /** Admin hoặc chủ hồ sơ: CRUD bảo hiểm / chứng chỉ / kinh nghiệm / NCKH / HĐ */
  canManageLinked: boolean;
  onEditPersonalInfo?: () => void;
  onProfileUpdated?: (p: UserProfile) => void;
};

type SectionModal = CvMainSection | CvSidebarSection | 'job' | null;

export function ProfileCvView({
  profile,
  canEditLayout,
  canAssignContracts,
  canManageLinked,
  onEditPersonalInfo,
  onProfileUpdated,
}: Props) {
  const [layout, setLayout] = useState<CvLayout>(() => parseCvLayout(profile.cvLayoutJson));
  const [content, setContent] = useState<CvContent>(() => parseCvContent(profile.cvContentJson));
  const [contracts, setContracts] = useState<Contract[]>([]);
  const [pool, setPool] = useState<Contract[]>([]);
  const [types, setTypes] = useState<CatalogType[]>([]);
  const [dragKey, setDragKey] = useState<string | null>(null);
  const [overKey, setOverKey] = useState<string | null>(null);
  const [dropContractsActive, setDropContractsActive] = useState(false);
  const [busy, setBusy] = useState(false);
  const [hint, setHint] = useState<string | null>(null);
  const [sectionModal, setSectionModal] = useState<SectionModal>(null);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Education / experience form
  const [entriesDraft, setEntriesDraft] = useState<CvEntry[]>([]);
  const [editingEntryIdx, setEditingEntryIdx] = useState<number | null>(null);
  const [entryForm, setEntryForm] = useState<CvEntry>(emptyEntry());

  // Identity form
  const [identityForm, setIdentityForm] = useState({
    identityNumber: '',
    identityIssuedDate: '',
    identityIssuedPlace: '',
  });

  // Sidebar forms
  const [jobTitleDraft, setJobTitleDraft] = useState('');
  const [objectiveDraft, setObjectiveDraft] = useState('');
  const [skillsDraft, setSkillsDraft] = useState<{ name: string; level: number }[]>([]);
  const [interestsDraft, setInterestsDraft] = useState<string[]>([]);

  // Contract form
  const [editingContract, setEditingContract] = useState<Contract | null>(null);
  const [contractForm, setContractForm] = useState({
    contractCode: '',
    typeItemId: '',
    startDate: todayIso(),
    endDate: '',
    salary: '0',
    allowance: '0',
    workingHours: '8',
    status: 1,
    signedDate: todayIso(),
    notes: '',
  });
  const [deleteContract, setDeleteContract] = useState<Contract | null>(null);
  const [themePanelOpen, setThemePanelOpen] = useState(false);
  const [linkedModal, setLinkedModal] = useState<LinkedHrKind | null>(null);
  const {
    insurances,
    certificates,
    researchWorks,
    experiences,
    reload: reloadLinked,
  } = useProfileLinkedRecords(profile.userId);

  const loadContracts = useCallback(async () => {
    const [mine, unassigned, typeList] = await Promise.all([
      contractsApi.getAll({ userId: profile.userId }),
      canAssignContracts ? contractsApi.getAll({ unassignedOnly: true }) : Promise.resolve([]),
      canManageLinked ? typesApi.getAll() : Promise.resolve([]),
    ]);
    setContracts(mine);
    setPool(unassigned);
    setTypes(typeList);
  }, [profile.userId, canAssignContracts, canManageLinked]);

  useEffect(() => {
    setLayout(parseCvLayout(profile.cvLayoutJson));
    setContent(parseCvContent(profile.cvContentJson));
  }, [profile.cvLayoutJson, profile.cvContentJson, profile.id]);

  useEffect(() => {
    void loadContracts().catch(() => {
      setContracts([]);
      setPool([]);
    });
  }, [loadContracts]);

  const initials = useMemo(
    () => profile.fullName.split(' ').slice(-2).map(w => w[0]).join('').toUpperCase() || '?',
    [profile.fullName],
  );

  const persistContent = async (next: CvContent) => {
    const updated = await userProfilesApi.updateCv(profile.userId, {
      cvContentJson: JSON.stringify(next),
    });
    setContent(parseCvContent(updated.cvContentJson));
    onProfileUpdated?.(updated);
    return updated;
  };

  const layoutRef = useRef(layout);
  layoutRef.current = layout;

  const persistLayout = async (next: CvLayout) => {
    setLayout(next);
    layoutRef.current = next;
    if (!canEditLayout) return;
    try {
      const updated = await userProfilesApi.updateCv(profile.userId, {
        cvLayoutJson: JSON.stringify(next),
      });
      onProfileUpdated?.(updated);
    } catch {
      setHint('Không lưu được thứ tự section');
    }
  };

  const themeSaveTimer = useRef<ReturnType<typeof setTimeout> | null>(null);

  useEffect(() => () => {
    if (themeSaveTimer.current) clearTimeout(themeSaveTimer.current);
  }, []);

  const persistThemeDebounced = (nextTheme: CvTheme) => {
    const next = { ...layoutRef.current, theme: nextTheme };
    setLayout(next);
    layoutRef.current = next;
    if (!canEditLayout) return;
    if (themeSaveTimer.current) clearTimeout(themeSaveTimer.current);
    themeSaveTimer.current = setTimeout(() => {
      const payload = layoutRef.current;
      void (async () => {
        try {
          const updated = await userProfilesApi.updateCv(profile.userId, {
            cvLayoutJson: JSON.stringify(payload),
          });
          onProfileUpdated?.(updated);
        } catch {
          setHint('Không lưu được màu CV');
        }
      })();
    }, 400);
  };

  const reorder = <T extends string>(list: T[], from: T, to: T): T[] => {
    const next = [...list];
    const fromIdx = next.indexOf(from);
    const toIdx = next.indexOf(to);
    if (fromIdx < 0 || toIdx < 0) return list;
    next.splice(fromIdx, 1);
    next.splice(toIdx, 0, from);
    return next;
  };

  const onGripDragStart = (zone: 'sidebar' | 'main', id: string) => (e: DragEvent) => {
    if (!canEditLayout) return;
    e.stopPropagation();
    e.dataTransfer.setData('application/x-cv-zone', zone);
    e.dataTransfer.setData('application/x-cv-section', id);
    e.dataTransfer.effectAllowed = 'move';
    setDragKey(`${zone}:${id}`);
  };

  const onDragOver = (zone: 'sidebar' | 'main', id: string) => (e: DragEvent) => {
    if (!canEditLayout || !dragKey?.startsWith(`${zone}:`)) return;
    e.preventDefault();
    setOverKey(`${zone}:${id}`);
  };

  const onDrop = (zone: 'sidebar' | 'main', target: string) => (e: DragEvent) => {
    e.preventDefault();
    const fromZone = e.dataTransfer.getData('application/x-cv-zone');
    const from = e.dataTransfer.getData('application/x-cv-section');
    setDragKey(null);
    setOverKey(null);
    if (fromZone !== zone || !from || from === target) return;
    if (zone === 'sidebar') {
      void persistLayout({
        ...layout,
        sidebar: reorder(layout.sidebar, from as CvSidebarSection, target as CvSidebarSection),
      });
    } else {
      void persistLayout({
        ...layout,
        main: reorder(layout.main, from as CvMainSection, target as CvMainSection),
      });
    }
  };

  const openSection = (id: SectionModal) => {
    const linkedKinds: LinkedHrKind[] = ['insurance', 'certificates', 'research', 'experiences'];
    if (!canEditLayout && id !== 'contracts' && !(id && linkedKinds.includes(id as LinkedHrKind))) return;
    if (id === 'contracts' && !canEditLayout && !canManageLinked) return;
    if (id && linkedKinds.includes(id as LinkedHrKind) && !canEditLayout && !canManageLinked) return;
    setError(null);

    if (id === 'education') {
      setEntriesDraft(content.education.map(e => ({ ...e, bullets: [...(e.bullets ?? [])] })));
      setEditingEntryIdx(null);
      setEntryForm(emptyEntry());
    }
    if (id === 'experience') {
      setEntriesDraft(content.experience.map(e => ({ ...e, bullets: [...(e.bullets ?? [])] })));
      setEditingEntryIdx(null);
      setEntryForm(emptyEntry());
    }
    if (id === 'identity') {
      setIdentityForm({
        identityNumber: profile.identityNumber ?? '',
        identityIssuedDate: profile.identityIssuedDate?.slice(0, 10) ?? '',
        identityIssuedPlace: profile.identityIssuedPlace ?? '',
      });
    }
    if (id === 'job') setJobTitleDraft(content.jobTitle);
    if (id === 'objective') setObjectiveDraft(content.objective);
    if (id === 'skills') setSkillsDraft(content.skills.map(s => ({ ...s })));
    if (id === 'interests') setInterestsDraft([...content.interests]);
    if (id === 'contracts') {
      setEditingContract(null);
      setContractForm({
        contractCode: '',
        typeItemId: types[0]?.id ?? '',
        startDate: todayIso(),
        endDate: '',
        salary: '0',
        allowance: '0',
        workingHours: '8',
        status: 1,
        signedDate: todayIso(),
        notes: '',
      });
    }
    if (id && linkedKinds.includes(id as LinkedHrKind)) {
      setLinkedModal(id as LinkedHrKind);
      return;
    }
    setSectionModal(id);
  };

  const onSectionClick = (id: SectionModal) => (e: MouseEvent) => {
    if ((e.target as HTMLElement).closest('[data-drag-handle]')) return;
    if ((e.target as HTMLElement).closest('[data-no-section-open]')) return;
    openSection(id);
  };

  const saveEntries = async (kind: 'education' | 'experience') => {
    setSaving(true);
    setError(null);
    try {
      const cleaned = entriesDraft
        .map(e => ({
          ...e,
          title: e.title.trim(),
          org: e.org.trim(),
          period: e.period.trim(),
          bullets: (e.bullets ?? []).map(b => b.trim()).filter(Boolean),
        }))
        .filter(e => e.title || e.org || e.period || e.bullets.length);
      const next = { ...content, [kind]: cleaned };
      await persistContent(next);
      setSectionModal(null);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Lưu thất bại');
    } finally {
      setSaving(false);
    }
  };

  const saveEntryForm = () => {
    const item = {
      ...entryForm,
      title: entryForm.title.trim(),
      org: entryForm.org.trim(),
      period: entryForm.period.trim(),
      bullets: (entryForm.bullets ?? []).map(b => b.trim()).filter(Boolean),
    };
    if (!item.title && !item.org) {
      setError('Nhập ít nhất tiêu đề hoặc tổ chức');
      return;
    }
    setError(null);
    if (editingEntryIdx === null) setEntriesDraft(d => [...d, item]);
    else {
      setEntriesDraft(d => d.map((x, i) => (i === editingEntryIdx ? item : x)));
    }
    setEditingEntryIdx(null);
    setEntryForm(emptyEntry());
  };

  const saveIdentity = async () => {
    setSaving(true);
    setError(null);
    try {
      const blank = (v: string) => (v.trim() ? v.trim() : null);
      const updated = await userProfilesApi.upsertByUserId(profile.userId, {
        fullName: profile.fullName,
        dateOfBirth: profile.dateOfBirth ?? null,
        gender: profile.gender,
        identityNumber: blank(identityForm.identityNumber),
        identityIssuedDate: blank(identityForm.identityIssuedDate),
        identityIssuedPlace: blank(identityForm.identityIssuedPlace),
        phoneNumber: profile.phoneNumber ?? null,
        email: profile.email ?? null,
        address: profile.address ?? null,
        provinceCode: profile.provinceCode ?? null,
        wardCode: profile.wardCode ?? null,
        nationality: profile.nationality ?? null,
        ethnicity: profile.ethnicity ?? null,
        religion: profile.religion ?? null,
        maritalStatus: profile.maritalStatus,
        avatarUrl: profile.avatarUrl ?? null,
        cvLayoutJson: profile.cvLayoutJson,
        cvContentJson: profile.cvContentJson,
      });
      onProfileUpdated?.(updated);
      setSectionModal(null);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Lưu giấy tờ thất bại');
    } finally {
      setSaving(false);
    }
  };

  const saveSidebarField = async () => {
    setSaving(true);
    setError(null);
    try {
      let next = { ...content };
      if (sectionModal === 'job') next = { ...next, jobTitle: jobTitleDraft.trim() };
      if (sectionModal === 'objective') next = { ...next, objective: objectiveDraft.trim() };
      if (sectionModal === 'skills') {
        next = {
          ...next,
          skills: skillsDraft
            .map(s => ({ name: s.name.trim(), level: Math.min(100, Math.max(0, s.level)) }))
            .filter(s => s.name),
        };
      }
      if (sectionModal === 'interests') {
        next = { ...next, interests: interestsDraft.map(s => s.trim()).filter(Boolean) };
      }
      await persistContent(next);
      setSectionModal(null);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Lưu thất bại');
    } finally {
      setSaving(false);
    }
  };

  const openContractEdit = (c: Contract | null) => {
    setEditingContract(c);
    setError(null);
    if (c) {
      setContractForm({
        contractCode: c.contractCode,
        typeItemId: c.typeItemId,
        startDate: c.startDate.slice(0, 10),
        endDate: c.endDate?.slice(0, 10) ?? '',
        salary: String(c.salary),
        allowance: String(c.allowance),
        workingHours: String(c.workingHours),
        status: c.status,
        signedDate: c.signedDate?.slice(0, 10) ?? '',
        notes: c.notes ?? '',
      });
    } else {
      setContractForm({
        contractCode: '',
        typeItemId: types[0]?.id ?? '',
        startDate: todayIso(),
        endDate: '',
        salary: '0',
        allowance: '0',
        workingHours: '8',
        status: 1,
        signedDate: todayIso(),
        notes: '',
      });
    }
  };

  const saveContract = async () => {
    if (!canManageLinked) return;
    setSaving(true);
    setError(null);
    try {
      const payload: CreateContractRequest = {
        contractCode: contractForm.contractCode,
        userId: profile.userId,
        typeItemId: contractForm.typeItemId,
        startDate: contractForm.startDate,
        endDate: contractForm.endDate || null,
        salary: Number(contractForm.salary) || 0,
        allowance: Number(contractForm.allowance) || 0,
        workingHours: Number(contractForm.workingHours) || 0,
        status: contractForm.status,
        signedDate: contractForm.signedDate || null,
        notes: contractForm.notes,
      };
      if (editingContract) await contractsApi.update(editingContract.id, payload);
      else await contractsApi.create(payload);
      await loadContracts();
      openContractEdit(null);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Lưu hợp đồng thất bại');
    } finally {
      setSaving(false);
    }
  };

  const assignContract = async (contractId: string, userId: string | null) => {
    setBusy(true);
    setHint(null);
    try {
      await contractsApi.assign(contractId, userId);
      await loadContracts();
      setHint(userId ? 'Đã gắn hợp đồng vào hồ sơ' : 'Đã gỡ hợp đồng khỏi hồ sơ');
    } catch (err) {
      setHint(err instanceof Error ? err.message : 'Gán hợp đồng thất bại');
    } finally {
      setBusy(false);
      setDropContractsActive(false);
    }
  };

  const onContractDragStart = (contractId: string, from: 'pool' | 'assigned') => (e: DragEvent) => {
    if (!canAssignContracts) return;
    e.stopPropagation();
    e.dataTransfer.setData('application/x-contract-id', contractId);
    e.dataTransfer.setData('application/x-contract-from', from);
    e.dataTransfer.effectAllowed = 'move';
  };

  const renderSidebarSection = (id: CvSidebarSection) => {
    const key = `sidebar:${id}`;
    const titles: Record<CvSidebarSection, string> = {
      objective: 'Mục tiêu nghề nghiệp',
      skills: 'Kỹ năng',
      interests: 'Sở thích',
    };
    return (
      <div
        key={id}
        className={`resume-side-block ${canEditLayout ? 'resume-side-block--clickable' : ''} ${overKey === key ? 'resume-side-block--over' : ''} ${dragKey === key ? 'opacity-50' : ''}`}
        onClick={onSectionClick(id)}
        onDragOver={onDragOver('sidebar', id)}
        onDrop={onDrop('sidebar', id)}
        onDragEnd={() => { setDragKey(null); setOverKey(null); }}
      >
        <div className="resume-side-title">
          {canEditLayout && (
            <span data-drag-handle draggable onDragStart={onGripDragStart('sidebar', id)}>
              <FontAwesomeIcon icon={faGripVertical} className="resume-grip resume-grip--light" />
            </span>
          )}
          {titles[id]}
          {canEditLayout && <FontAwesomeIcon icon={faPenToSquare} className="ml-auto text-xs text-white/40" />}
        </div>
        {id === 'objective' && (
          <p className="resume-side-text">{content.objective || 'Nhấn để thêm mục tiêu nghề nghiệp.'}</p>
        )}
        {id === 'skills' && (
          content.skills.length === 0 ? (
            <p className="resume-side-muted">Nhấn để thêm kỹ năng</p>
          ) : (
            <ul className="resume-skills">
              {content.skills.map(s => (
                <li key={s.name}>
                  <div className="resume-skill-row">
                    <span>{s.name}</span>
                    <span>{Math.min(100, Math.max(0, s.level))}%</span>
                  </div>
                  <div className="resume-skill-track">
                    <div className="resume-skill-fill" style={{ width: `${Math.min(100, Math.max(0, s.level))}%` }} />
                  </div>
                </li>
              ))}
            </ul>
          )
        )}
        {id === 'interests' && (
          content.interests.length === 0 ? (
            <p className="resume-side-muted">Nhấn để thêm sở thích</p>
          ) : (
            <ul className="resume-interests">
              {content.interests.map(i => <li key={i}>{i}</li>)}
            </ul>
          )
        )}
      </div>
    );
  };

  const renderMainSection = (id: CvMainSection) => {
    const key = `main:${id}`;
    const meta: Record<CvMainSection, { title: string; icon: typeof faLightbulb }> = {
      education: { title: 'Học vấn', icon: faLightbulb },
      experience: { title: 'Kinh nghiệm (CV tự do)', icon: faUsers },
      experiences: { title: 'Kinh nghiệm làm việc', icon: faBusinessTime },
      contracts: { title: 'Hợp đồng lao động', icon: faFileContract },
      insurance: { title: 'Bảo hiểm', icon: faShieldHalved },
      certificates: { title: 'Chứng chỉ', icon: faAward },
      research: { title: 'Công trình nghiên cứu', icon: faFlask },
      identity: { title: 'Giấy tờ tùy thân', icon: faIdCard },
    };
    const linkedKinds: LinkedHrKind[] = ['insurance', 'certificates', 'research', 'experiences'];
    const clickable = canEditLayout
      || (id === 'contracts' && canManageLinked)
      || (linkedKinds.includes(id as LinkedHrKind) && canManageLinked);

    return (
      <section
        key={id}
        className={`resume-main-block ${clickable ? 'resume-main-block--clickable' : ''} ${overKey === key ? 'resume-main-block--over' : ''} ${dragKey === key ? 'opacity-50' : ''}`}
        onClick={onSectionClick(id)}
        onDragOver={onDragOver('main', id)}
        onDrop={onDrop('main', id)}
        onDragEnd={() => { setDragKey(null); setOverKey(null); }}
      >
        <div className="resume-main-head">
          {canEditLayout && (
            <span data-drag-handle draggable onDragStart={onGripDragStart('main', id)}>
              <FontAwesomeIcon icon={faGripVertical} className="resume-grip" />
            </span>
          )}
          <span className="resume-main-icon">
            <FontAwesomeIcon icon={meta[id].icon} />
          </span>
          <h4>{meta[id].title}</h4>
          {clickable && (
            <span className="resume-manage-link">
              <FontAwesomeIcon icon={faPenToSquare} className="mr-1" />
              Quản lý
            </span>
          )}
        </div>

        {id === 'education' && <EntryList entries={content.education} empty="Nhấn để thêm học vấn" />}
        {id === 'experience' && <EntryList entries={content.experience} empty="Nhấn để thêm kinh nghiệm (CV tự do)" />}
        {id === 'identity' && (
          <div className="resume-identity">
            <p><strong>CCCD/CMND:</strong> {profile.identityNumber || '—'}</p>
            <p><strong>Ngày cấp:</strong> {formatDate(profile.identityIssuedDate)}</p>
            <p><strong>Nơi cấp:</strong> {profile.identityIssuedPlace || '—'}</p>
          </div>
        )}
        {id === 'experiences' && (
          <LinkedHrPreview
            kind="experiences"
            insurances={insurances}
            certificates={certificates}
            researchWorks={researchWorks}
            experiences={experiences}
            emptyHint={canManageLinked ? 'Nhấn để quản lý kinh nghiệm gắn hồ sơ' : 'Chưa có kinh nghiệm'}
          />
        )}
        {id === 'insurance' && (
          <LinkedHrPreview
            kind="insurance"
            insurances={insurances}
            certificates={certificates}
            researchWorks={researchWorks}
            experiences={experiences}
            emptyHint={canManageLinked ? 'Nhấn để quản lý bảo hiểm gắn hồ sơ' : 'Chưa có bảo hiểm'}
          />
        )}
        {id === 'certificates' && (
          <LinkedHrPreview
            kind="certificates"
            insurances={insurances}
            certificates={certificates}
            researchWorks={researchWorks}
            experiences={experiences}
            emptyHint={canManageLinked ? 'Nhấn để quản lý chứng chỉ gắn hồ sơ' : 'Chưa có chứng chỉ'}
          />
        )}
        {id === 'research' && (
          <LinkedHrPreview
            kind="research"
            insurances={insurances}
            certificates={certificates}
            researchWorks={researchWorks}
            experiences={experiences}
            emptyHint={canManageLinked ? 'Nhấn để quản lý công trình gắn hồ sơ' : 'Chưa có công trình'}
          />
        )}
        {id === 'contracts' && (
          <div
            data-no-section-open
            className={`resume-contracts ${dropContractsActive ? 'resume-contracts--active' : ''}`}
            onDragOver={e => {
              if (!canAssignContracts) return;
              if (!e.dataTransfer.types.includes('application/x-contract-id')) return;
              e.preventDefault();
              e.stopPropagation();
              setDropContractsActive(true);
            }}
            onDragLeave={() => setDropContractsActive(false)}
            onDrop={e => {
              e.preventDefault();
              e.stopPropagation();
              const cid = e.dataTransfer.getData('application/x-contract-id');
              const from = e.dataTransfer.getData('application/x-contract-from');
              setDropContractsActive(false);
              if (cid && from === 'pool') void assignContract(cid, profile.userId);
            }}
          >
            {contracts.length === 0 ? (
              <p className="resume-empty">
                {canManageLinked ? 'Nhấn để quản lý hợp đồng' : 'Chưa có hợp đồng'}
              </p>
            ) : (
              <ul className="resume-entry-list">
                {contracts.map(c => (
                  <li
                    key={c.id}
                    className="resume-entry"
                    draggable={canAssignContracts}
                    onDragStart={onContractDragStart(c.id, 'assigned')}
                  >
                    <div className="resume-entry-top">
                      <p className="resume-entry-title">{c.typeItemName || 'Hợp đồng lao động'}</p>
                      <span className="resume-entry-period">
                        {formatDate(c.startDate)} – {c.endDate ? formatDate(c.endDate) : 'Hiện tại'}
                      </span>
                    </div>
                    <p className="resume-entry-org">{c.contractCode} · {c.statusLabel}</p>
                    <ul>
                      <li>Lương: {formatMoney(c.salary)}{c.allowance > 0 ? ` · Phụ cấp: ${formatMoney(c.allowance)}` : ''}</li>
                      <li>Giờ làm: {c.workingHours}h</li>
                    </ul>
                  </li>
                ))}
              </ul>
            )}
          </div>
        )}
      </section>
    );
  };

  const entryModalOpen = sectionModal === 'education' || sectionModal === 'experience';
  const entryKind = sectionModal === 'education' ? 'education' : 'experience';
  const avatarSrc = resolveMediaUrl(profile.avatarUrl);
  const theme = layout.theme ?? DEFAULT_CV_THEME;

  const updateTheme = (patch: Partial<CvTheme>) => {
    const nextTheme = parseCvTheme({ ...theme, ...patch });
    persistThemeDebounced(nextTheme);
  };

  const applyPreset = (presetTheme: CvTheme) => {
    persistThemeDebounced({ ...presetTheme });
  };

  const themeStyle = {
    '--resume-sidebar-bg': theme.sidebarBg,
    '--resume-accent': theme.accent,
    '--resume-sidebar-name': theme.sidebarName,
    '--resume-sidebar-text': theme.sidebarText,
    '--resume-sidebar-muted': theme.sidebarMuted,
    '--resume-main-bg': theme.mainBg,
    '--resume-heading': theme.heading,
    '--resume-body': theme.bodyText,
    '--resume-muted': theme.mutedText,
  } as CSSProperties;

  const themeGroups: { title: string; fields: { key: keyof CvTheme; label: string }[] }[] = [
    {
      title: 'Cột trái',
      fields: [
        { key: 'sidebarBg', label: 'Nền' },
        { key: 'accent', label: 'Nhấn' },
        { key: 'sidebarName', label: 'Tên / tiêu đề' },
        { key: 'sidebarText', label: 'Đoạn văn' },
        { key: 'sidebarMuted', label: 'Chữ phụ' },
      ],
    },
    {
      title: 'Cột phải · đoạn văn',
      fields: [
        { key: 'mainBg', label: 'Nền' },
        { key: 'heading', label: 'Tiêu đề' },
        { key: 'bodyText', label: 'Đoạn văn' },
        { key: 'mutedText', label: 'Chữ phụ' },
      ],
    },
  ];

  const activePresetId = CV_THEME_PRESETS.find(p =>
    (Object.keys(DEFAULT_CV_THEME) as (keyof CvTheme)[]).every(k => p.theme[k] === theme[k]),
  )?.id;

  const onThemeHexInput = (key: keyof CvTheme, raw: string) => {
    let value = raw.trim();
    if (!value.startsWith('#')) value = `#${value}`;
    if (!/^#([0-9a-fA-F]{3}|[0-9a-fA-F]{6})$/.test(value)) return;
    updateTheme({ [key]: value });
  };

  const printCv = () => {
    setThemePanelOpen(false);
    window.setTimeout(() => window.print(), 50);
  };

  return (
    <div>
      <div className="resume-toolbar no-print">
        <button type="button" className="admin-btn-secondary !py-1.5 !text-xs" onClick={printCv}>
          <FontAwesomeIcon icon={faPrint} className="mr-1.5" />
          In CV
        </button>
      </div>
      <div className="resume-shell">
      <article className="resume-page animate-fade-in" style={themeStyle}>
        <aside className="resume-sidebar">
          {canEditLayout && (
            <div className="resume-sidebar-theme" data-no-section-open>
              <button
                type="button"
                className={`resume-sidebar-theme-btn ${themePanelOpen ? 'resume-sidebar-theme-btn--open' : ''}`}
                title="Đổi màu CV"
                aria-expanded={themePanelOpen}
                onClick={() => setThemePanelOpen(o => !o)}
              >
                <FontAwesomeIcon icon={faPalette} />
              </button>
              {themePanelOpen && (
                <div className="resume-sidebar-theme-panel animate-fade-in">
                  <div className="resume-sidebar-theme-panel-head">
                    <span>Màu sắc & chữ</span>
                    <button
                      type="button"
                      className="resume-sidebar-theme-reset"
                      title="Khôi phục mặc định"
                      onClick={() => applyPreset(DEFAULT_CV_THEME)}
                    >
                      <FontAwesomeIcon icon={faRotateLeft} />
                    </button>
                  </div>
                  <div className="resume-theme-presets">
                    {CV_THEME_PRESETS.map(p => (
                      <button
                        key={p.id}
                        type="button"
                        title={p.label}
                        className={`resume-theme-preset ${activePresetId === p.id ? 'resume-theme-preset--active' : ''}`}
                        style={{
                          background: `linear-gradient(135deg, ${p.theme.sidebarBg} 55%, ${p.theme.accent} 55%)`,
                        }}
                        onClick={() => applyPreset(p.theme)}
                      />
                    ))}
                  </div>
                  {themeGroups.map(group => (
                    <div key={group.title} className="resume-sidebar-theme-group">
                      <p className="resume-sidebar-theme-group-title">{group.title}</p>
                      <div className="resume-sidebar-theme-fields">
                        {group.fields.map(f => (
                          <label key={f.key} className="resume-sidebar-theme-field" htmlFor={`cv-side-theme-${f.key}`}>
                            <span>{f.label}</span>
                            <span className="resume-sidebar-theme-inputs">
                              <input
                                id={`cv-side-theme-${f.key}`}
                                type="color"
                                value={theme[f.key]}
                                onChange={e => updateTheme({ [f.key]: e.target.value })}
                              />
                              <input
                                type="text"
                                defaultValue={theme[f.key]}
                                key={`${f.key}-${theme[f.key]}`}
                                maxLength={7}
                                spellCheck={false}
                                onBlur={e => onThemeHexInput(f.key, e.target.value)}
                                onKeyDown={e => {
                                  if (e.key === 'Enter') {
                                    e.preventDefault();
                                    onThemeHexInput(f.key, (e.target as HTMLInputElement).value);
                                  }
                                }}
                              />
                            </span>
                          </label>
                        ))}
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>
          )}
          <button
            type="button"
            className={`resume-photo-wrap ${canEditLayout ? 'resume-photo-wrap--clickable' : ''}`}
            onClick={() => canEditLayout && onEditPersonalInfo?.()}
            disabled={!canEditLayout || !onEditPersonalInfo}
            title={canEditLayout ? 'Sửa thông tin cá nhân' : undefined}
          >
            <div className="resume-photo">
              {avatarSrc ? <img src={avatarSrc} alt="" /> : <span>{initials}</span>}
            </div>
            {canEditLayout && (
              <span className="resume-photo-edit">
                <FontAwesomeIcon icon={faPenToSquare} />
              </span>
            )}
          </button>
          <button
            type="button"
            className={`resume-name ${canEditLayout ? 'resume-name--clickable' : ''}`}
            onClick={() => canEditLayout && onEditPersonalInfo?.()}
            disabled={!canEditLayout || !onEditPersonalInfo}
          >
            {profile.fullName}
            {canEditLayout && <FontAwesomeIcon icon={faPenToSquare} className="ml-1.5 text-[11px] opacity-40" />}
          </button>
          <button
            type="button"
            className={`resume-role ${canEditLayout ? 'resume-role--clickable' : ''}`}
            onClick={() => canEditLayout && openSection('job')}
            disabled={!canEditLayout}
          >
            {content.jobTitle || 'Nhấn để thêm chức danh'}
            {canEditLayout && <FontAwesomeIcon icon={faPenToSquare} className="ml-1.5 text-[10px] opacity-50" />}
          </button>

          <ul
            className={`resume-contact ${canEditLayout ? 'resume-contact--clickable' : ''}`}
            onClick={() => canEditLayout && onEditPersonalInfo?.()}
            role={canEditLayout ? 'button' : undefined}
            tabIndex={canEditLayout ? 0 : undefined}
            onKeyDown={e => {
              if (!canEditLayout) return;
              if (e.key === 'Enter' || e.key === ' ') {
                e.preventDefault();
                onEditPersonalInfo?.();
              }
            }}
          >
            {profile.phoneNumber ? (
              <li><FontAwesomeIcon icon={faPhone} /><span>{profile.phoneNumber}</span></li>
            ) : canEditLayout ? (
              <li className="resume-contact-placeholder"><FontAwesomeIcon icon={faPhone} /><span>Thêm số điện thoại</span></li>
            ) : null}
            {profile.email ? (
              <li><FontAwesomeIcon icon={faEnvelope} /><span>{profile.email}</span></li>
            ) : canEditLayout ? (
              <li className="resume-contact-placeholder"><FontAwesomeIcon icon={faEnvelope} /><span>Thêm email</span></li>
            ) : null}
            {(profile.address || profile.provinceCode) ? (
              <li>
                <FontAwesomeIcon icon={faLocationDot} />
                <span>{profile.address || profile.provinceCode}</span>
              </li>
            ) : canEditLayout ? (
              <li className="resume-contact-placeholder"><FontAwesomeIcon icon={faLocationDot} /><span>Thêm địa chỉ</span></li>
            ) : null}
            {profile.dateOfBirth ? (
              <li><FontAwesomeIcon icon={faBirthdayCake} /><span>{formatDate(profile.dateOfBirth)}</span></li>
            ) : canEditLayout ? (
              <li className="resume-contact-placeholder"><FontAwesomeIcon icon={faBirthdayCake} /><span>Thêm ngày sinh</span></li>
            ) : null}
            <li>
              <FontAwesomeIcon icon={faUser} />
              <span>{GENDER_LABELS[(profile.gender ?? 0) as Gender]}</span>
            </li>
            {canEditLayout && (
              <li className="resume-contact-hint">
                <FontAwesomeIcon icon={faPenToSquare} />
                <span>Nhấn để sửa thông tin cá nhân</span>
              </li>
            )}
          </ul>

          {layout.sidebar.map(renderSidebarSection)}
        </aside>

        <div className="resume-main">
          {(canEditLayout || canManageLinked) && (
            <p className="resume-hint mb-4">
              Nhấn vào từng mục để chỉnh sửa
              {canEditLayout ? ' · kéo ⋮⋮ để sắp xếp' : ''}
            </p>
          )}
          {layout.main.map(renderMainSection)}
        </div>
      </article>

      {canAssignContracts && (
        <aside
          className="cv-pool animate-fade-in"
          onDragOver={e => e.preventDefault()}
          onDrop={e => {
            e.preventDefault();
            const id = e.dataTransfer.getData('application/x-contract-id');
            const from = e.dataTransfer.getData('application/x-contract-from');
            if (id && from === 'assigned') void assignContract(id, null);
          }}
        >
          <h4 className="cv-pool-title">
            <FontAwesomeIcon icon={faBriefcase} className="mr-1.5 text-sky-600" />
            Hợp đồng chưa gán
          </h4>
          <p className="cv-pool-desc">Kéo vào mục Hợp đồng trên CV</p>
          {hint && <p className="cv-toast">{hint}</p>}
          {pool.length === 0 ? (
            <p className="cv-empty mt-4">Không còn HĐ trống</p>
          ) : (
            <ul className="cv-pool-list">
              {pool.map(c => (
                <li
                  key={c.id}
                  className="cv-pool-item"
                  draggable
                  onDragStart={onContractDragStart(c.id, 'pool')}
                >
                  <FontAwesomeIcon icon={faGripVertical} className="text-slate-300" />
                  <div className="min-w-0">
                    <p className="truncate font-mono text-xs font-semibold">{c.contractCode}</p>
                    <p className="truncate text-[11px] text-slate-500">{c.typeItemName || '—'}</p>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </aside>
      )}
      </div>

      {/* ── Học vấn / Kinh nghiệm CRUD ── */}
      <Modal
        open={entryModalOpen}
        onClose={() => setSectionModal(null)}
        title={entryKind === 'education' ? 'Quản lý học vấn' : 'Quản lý kinh nghiệm làm việc'}
        description="Thêm · sửa · xóa từng mục"
        size="xl"
      >
        <div className="max-h-[70vh] space-y-4 overflow-y-auto pr-1">
          {error && <div className="alert-error">{error}</div>}

          <div className="rounded-xl border border-slate-200 p-3">
            <p className="mb-2 text-xs font-semibold uppercase tracking-wide text-slate-400">
              {editingEntryIdx === null ? 'Thêm mới' : `Sửa mục #${editingEntryIdx + 1}`}
            </p>
            <div className="grid gap-2 sm:grid-cols-2">
              <input
                className="admin-input"
                placeholder={entryKind === 'education' ? 'Ngành / chuyên môn' : 'Vị trí'}
                value={entryForm.title}
                onChange={e => setEntryForm(f => ({ ...f, title: e.target.value }))}
              />
              <input
                className="admin-input"
                placeholder="2014 - 2017"
                value={entryForm.period}
                onChange={e => setEntryForm(f => ({ ...f, period: e.target.value }))}
              />
              <input
                className="admin-input sm:col-span-2"
                placeholder={entryKind === 'education' ? 'Trường / tổ chức' : 'Công ty'}
                value={entryForm.org}
                onChange={e => setEntryForm(f => ({ ...f, org: e.target.value }))}
              />
              <textarea
                className="admin-input min-h-[72px] sm:col-span-2"
                placeholder="Mỗi dòng một mô tả"
                value={(entryForm.bullets ?? []).join('\n')}
                onChange={e => setEntryForm(f => ({ ...f, bullets: e.target.value.split('\n') }))}
              />
            </div>
            <div className="mt-2 flex gap-2">
              <button type="button" className="admin-btn-primary !py-1.5 !text-xs" onClick={saveEntryForm}>
                <FontAwesomeIcon icon={editingEntryIdx === null ? faPlus : faPenToSquare} />
                {editingEntryIdx === null ? 'Thêm vào danh sách' : 'Cập nhật mục'}
              </button>
              {editingEntryIdx !== null && (
                <button
                  type="button"
                  className="admin-btn-secondary !py-1.5 !text-xs"
                  onClick={() => { setEditingEntryIdx(null); setEntryForm(emptyEntry()); }}
                >
                  Hủy sửa
                </button>
              )}
            </div>
          </div>

          <ul className="space-y-2">
            {entriesDraft.length === 0 && (
              <li className="resume-empty">Chưa có mục nào</li>
            )}
            {entriesDraft.map((e, i) => (
              <li key={i} className="rounded-xl border border-slate-200 bg-slate-50/80 p-3">
                <div className="flex items-start justify-between gap-2">
                  <div>
                    <p className="font-semibold text-slate-800">{e.title || '—'}</p>
                    <p className="text-sm text-slate-600">{e.org} {e.period ? `· ${e.period}` : ''}</p>
                  </div>
                  <div className="flex gap-1">
                    <button
                      type="button"
                      className="admin-btn-icon"
                      title="Sửa"
                      onClick={() => {
                        setEditingEntryIdx(i);
                        setEntryForm({ ...e, bullets: [...(e.bullets ?? [])] });
                      }}
                    >
                      <FontAwesomeIcon icon={faPenToSquare} />
                    </button>
                    <button
                      type="button"
                      className="admin-btn-icon text-red-500"
                      title="Xóa"
                      onClick={() => setEntriesDraft(d => d.filter((_, j) => j !== i))}
                    >
                      <FontAwesomeIcon icon={faTrashCan} />
                    </button>
                  </div>
                </div>
              </li>
            ))}
          </ul>

          <div className="flex justify-end gap-2 pt-1">
            <button type="button" className="admin-btn-secondary" onClick={() => setSectionModal(null)}>Đóng</button>
            <button
              type="button"
              className="admin-btn-primary"
              disabled={saving}
              onClick={() => void saveEntries(entryKind)}
            >
              {saving ? 'Đang lưu...' : 'Lưu thay đổi'}
            </button>
          </div>
        </div>
      </Modal>

      {/* ── Giấy tờ tùy thân ── */}
      <Modal
        open={sectionModal === 'identity'}
        onClose={() => setSectionModal(null)}
        title="Giấy tờ tùy thân"
        description="CCCD / CMND"
        size="md"
      >
        <div className="space-y-3">
          {error && <div className="alert-error">{error}</div>}
          <label className="block">
            <span className="admin-label">Số CCCD/CMND</span>
            <input
              className="admin-input font-mono"
              value={identityForm.identityNumber}
              onChange={e => setIdentityForm(f => ({ ...f, identityNumber: e.target.value }))}
            />
          </label>
          <label className="block">
            <span className="admin-label">Ngày cấp</span>
            <input
              type="date"
              className="admin-input"
              value={identityForm.identityIssuedDate}
              onChange={e => setIdentityForm(f => ({ ...f, identityIssuedDate: e.target.value }))}
            />
          </label>
          <label className="block">
            <span className="admin-label">Nơi cấp</span>
            <input
              className="admin-input"
              value={identityForm.identityIssuedPlace}
              onChange={e => setIdentityForm(f => ({ ...f, identityIssuedPlace: e.target.value }))}
            />
          </label>
          <div className="flex justify-end gap-2 pt-2">
            <button type="button" className="admin-btn-secondary" onClick={() => setSectionModal(null)}>Hủy</button>
            <button type="button" className="admin-btn-primary" disabled={saving} onClick={() => void saveIdentity()}>
              {saving ? 'Đang lưu...' : 'Lưu'}
            </button>
          </div>
        </div>
      </Modal>

      {/* ── Hợp đồng CRUD ── */}
      <Modal
        open={sectionModal === 'contracts'}
        onClose={() => setSectionModal(null)}
        title="Hợp đồng lao động"
        description={`Gắn với ${profile.fullName}`}
        size="xl"
      >
        <div className="max-h-[70vh] space-y-4 overflow-y-auto pr-1">
          {error && <div className="alert-error">{error}</div>}

          {canManageLinked && (
            <div className="rounded-xl border border-slate-200 p-3">
              <p className="mb-2 text-xs font-semibold uppercase tracking-wide text-slate-400">
                {editingContract ? `Sửa ${editingContract.contractCode}` : 'Thêm hợp đồng mới'}
              </p>
              <div className="grid gap-2 sm:grid-cols-2">
                <input
                  className="admin-input font-mono"
                  placeholder="Mã HĐ"
                  value={contractForm.contractCode}
                  onChange={e => setContractForm(f => ({ ...f, contractCode: e.target.value.toUpperCase() }))}
                />
                <select
                  className="admin-input"
                  value={contractForm.typeItemId}
                  onChange={e => setContractForm(f => ({ ...f, typeItemId: e.target.value }))}
                >
                  <option value="">— Loại HĐ —</option>
                  {types.map(t => <option key={t.id} value={t.id}>{t.name}</option>)}
                </select>
                <input type="date" className="admin-input" value={contractForm.startDate} onChange={e => setContractForm(f => ({ ...f, startDate: e.target.value }))} />
                <input type="date" className="admin-input" value={contractForm.endDate} onChange={e => setContractForm(f => ({ ...f, endDate: e.target.value }))} />
                <input type="number" className="admin-input" placeholder="Lương" value={contractForm.salary} onChange={e => setContractForm(f => ({ ...f, salary: e.target.value }))} />
                <input type="number" className="admin-input" placeholder="Phụ cấp" value={contractForm.allowance} onChange={e => setContractForm(f => ({ ...f, allowance: e.target.value }))} />
                <input type="number" className="admin-input" placeholder="Giờ làm" value={contractForm.workingHours} onChange={e => setContractForm(f => ({ ...f, workingHours: e.target.value }))} />
                <select className="admin-input" value={contractForm.status} onChange={e => setContractForm(f => ({ ...f, status: Number(e.target.value) }))}>
                  {CONTRACT_STATUS.map(s => <option key={s.value} value={s.value}>{s.label}</option>)}
                </select>
                <input type="date" className="admin-input" value={contractForm.signedDate} onChange={e => setContractForm(f => ({ ...f, signedDate: e.target.value }))} />
                <input className="admin-input" placeholder="Ghi chú" value={contractForm.notes} onChange={e => setContractForm(f => ({ ...f, notes: e.target.value }))} />
              </div>
              <div className="mt-2 flex gap-2">
                <button
                  type="button"
                  className="admin-btn-primary !py-1.5 !text-xs"
                  disabled={saving || !contractForm.contractCode || !contractForm.typeItemId}
                  onClick={() => void saveContract()}
                >
                  <FontAwesomeIcon icon={editingContract ? faPenToSquare : faPlus} />
                  {saving ? 'Đang lưu...' : editingContract ? 'Cập nhật HĐ' : 'Thêm HĐ'}
                </button>
                {editingContract && (
                  <button type="button" className="admin-btn-secondary !py-1.5 !text-xs" onClick={() => openContractEdit(null)}>
                    Hủy sửa
                  </button>
                )}
              </div>
            </div>
          )}

          <ul className="space-y-2">
            {contracts.length === 0 && <li className="resume-empty">Chưa có hợp đồng</li>}
            {contracts.map(c => (
              <li key={c.id} className="rounded-xl border border-slate-200 bg-slate-50/80 p-3">
                <div className="flex items-start justify-between gap-2">
                  <div>
                    <p className="font-mono text-sm font-semibold">{c.contractCode}</p>
                    <p className="text-sm text-slate-600">{c.typeItemName} · {c.statusLabel}</p>
                    <p className="text-xs text-slate-500">
                      {formatDate(c.startDate)} – {c.endDate ? formatDate(c.endDate) : 'Hiện tại'} · Lương {formatMoney(c.salary)}
                    </p>
                  </div>
                  {canManageLinked && (
                    <div className="flex gap-1">
                      <button type="button" className="admin-btn-icon" title="Sửa" onClick={() => openContractEdit(c)}>
                        <FontAwesomeIcon icon={faPenToSquare} />
                      </button>
                      {canAssignContracts && (
                        <button type="button" className="admin-btn-icon text-amber-600" title="Gỡ khỏi hồ sơ" disabled={busy} onClick={() => void assignContract(c.id, null)}>
                          Gỡ
                        </button>
                      )}
                      <button type="button" className="admin-btn-icon text-red-500" title="Xóa" onClick={() => setDeleteContract(c)}>
                        <FontAwesomeIcon icon={faTrashCan} />
                      </button>
                    </div>
                  )}
                </div>
              </li>
            ))}
          </ul>

          {canAssignContracts && pool.length > 0 && (
            <div>
              <p className="mb-2 text-xs font-semibold text-slate-500">Gán nhanh từ HĐ chưa gắn</p>
              <div className="flex flex-wrap gap-2">
                {pool.map(c => (
                  <button
                    key={c.id}
                    type="button"
                    className="rounded-lg border border-sky-200 bg-sky-50 px-2.5 py-1 text-xs font-medium text-sky-700 hover:bg-sky-100"
                    disabled={busy}
                    onClick={() => void assignContract(c.id, profile.userId)}
                  >
                    + {c.contractCode}
                  </button>
                ))}
              </div>
            </div>
          )}

          <div className="flex justify-end">
            <button type="button" className="admin-btn-secondary" onClick={() => setSectionModal(null)}>Đóng</button>
          </div>
        </div>
      </Modal>

      {/* ── Sidebar: job / objective / skills / interests ── */}
      <Modal
        open={sectionModal === 'job' || sectionModal === 'objective' || sectionModal === 'skills' || sectionModal === 'interests'}
        onClose={() => setSectionModal(null)}
        title={
          sectionModal === 'job' ? 'Chức danh'
            : sectionModal === 'objective' ? 'Mục tiêu nghề nghiệp'
              : sectionModal === 'skills' ? 'Kỹ năng'
                : 'Sở thích'
        }
        size="md"
      >
        <div className="space-y-3">
          {error && <div className="alert-error">{error}</div>}
          {sectionModal === 'job' && (
            <input className="admin-input" value={jobTitleDraft} onChange={e => setJobTitleDraft(e.target.value)} placeholder="Lập trình viên" />
          )}
          {sectionModal === 'objective' && (
            <textarea className="admin-input min-h-[120px]" value={objectiveDraft} onChange={e => setObjectiveDraft(e.target.value)} />
          )}
          {sectionModal === 'skills' && (
            <div className="space-y-2">
              {skillsDraft.map((s, i) => (
                <div key={i} className="flex gap-2">
                  <input className="admin-input" value={s.name} placeholder="Tên kỹ năng" onChange={e => setSkillsDraft(d => d.map((x, j) => j === i ? { ...x, name: e.target.value } : x))} />
                  <input type="number" className="admin-input w-20" min={0} max={100} value={s.level} onChange={e => setSkillsDraft(d => d.map((x, j) => j === i ? { ...x, level: Number(e.target.value) || 0 } : x))} />
                  <button type="button" className="admin-btn-icon text-red-500" onClick={() => setSkillsDraft(d => d.filter((_, j) => j !== i))}>
                    <FontAwesomeIcon icon={faTrashCan} />
                  </button>
                </div>
              ))}
              <button type="button" className="text-xs font-medium text-sky-600" onClick={() => setSkillsDraft(d => [...d, { name: '', level: 70 }])}>
                + Thêm kỹ năng
              </button>
            </div>
          )}
          {sectionModal === 'interests' && (
            <div className="space-y-2">
              {interestsDraft.map((v, i) => (
                <div key={i} className="flex gap-2">
                  <input className="admin-input" value={v} onChange={e => setInterestsDraft(d => d.map((x, j) => j === i ? e.target.value : x))} />
                  <button type="button" className="admin-btn-icon text-red-500" onClick={() => setInterestsDraft(d => d.filter((_, j) => j !== i))}>
                    <FontAwesomeIcon icon={faTrashCan} />
                  </button>
                </div>
              ))}
              <button type="button" className="text-xs font-medium text-sky-600" onClick={() => setInterestsDraft(d => [...d, ''])}>
                + Thêm sở thích
              </button>
            </div>
          )}
          <div className="flex justify-end gap-2 pt-2">
            <button type="button" className="admin-btn-secondary" onClick={() => setSectionModal(null)}>Hủy</button>
            <button type="button" className="admin-btn-primary" disabled={saving} onClick={() => void saveSidebarField()}>
              {saving ? 'Đang lưu...' : 'Lưu'}
            </button>
          </div>
        </div>
      </Modal>

      <ConfirmDialog
        open={deleteContract !== null}
        onClose={() => setDeleteContract(null)}
        onConfirm={async () => {
          if (!deleteContract) return;
          await contractsApi.delete(deleteContract.id);
          setDeleteContract(null);
          await loadContracts();
        }}
        title="Xóa hợp đồng"
        message={`Xóa vĩnh viễn hợp đồng "${deleteContract?.contractCode}"?`}
        confirmText="Xóa"
        variant="danger"
      />

      <ProfileLinkedRecordsModals
        staffId={profile.userId}
        staffName={profile.fullName}
        canManage={canManageLinked}
        active={linkedModal}
        onClose={() => setLinkedModal(null)}
        insurances={insurances}
        certificates={certificates}
        researchWorks={researchWorks}
        experiences={experiences}
        onChanged={reloadLinked}
      />
    </div>
  );
}

function EntryList({ entries, empty }: { entries: CvEntry[]; empty: string }) {
  if (entries.length === 0) return <p className="resume-empty">{empty}</p>;
  return (
    <ul className="resume-entry-list">
      {entries.map((e, idx) => (
        <li key={`${e.title}-${idx}`} className="resume-entry">
          <div className="resume-entry-top">
            <p className="resume-entry-title">{e.title || '—'}</p>
            <span className="resume-entry-period">{e.period || ''}</span>
          </div>
          {e.org && <p className="resume-entry-org">{e.org}</p>}
          {e.bullets?.filter(Boolean).length > 0 && (
            <ul>
              {e.bullets.filter(Boolean).map((b, i) => <li key={i}>{b}</li>)}
            </ul>
          )}
        </li>
      ))}
    </ul>
  );
}

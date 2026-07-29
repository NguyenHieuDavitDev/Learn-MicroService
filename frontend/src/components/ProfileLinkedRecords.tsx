import { useCallback, useEffect, useState } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faAward,
  faFlask,
  faPenToSquare,
  faPlus,
  faShieldHalved,
  faTrashCan,
} from '@fortawesome/free-solid-svg-icons';
import {
  CERTIFICATE_TYPES,
  certificatesApi,
  type Certificate,
  type CreateCertificateRequest,
} from '../services/certificatesApi';
import {
  INSURANCE_STATUS,
  INSURANCE_TYPES,
  insuranceApi,
  type CreateInsuranceRequest,
  type InsuranceInfo,
} from '../services/insuranceApi';
import {
  RESEARCH_TYPES,
  researchWorksApi,
  type CreateResearchWorkRequest,
  type ResearchWork,
} from '../services/researchWorksApi';
import {
  experiencesApi,
  type CreateExperienceRequest,
  type Experience,
} from '../services/experiencesApi';
import { ConfirmDialog } from './ui/ConfirmDialog';
import { Modal } from './ui/Modal';

export type LinkedHrKind = 'insurance' | 'certificates' | 'research' | 'experiences';

function formatDate(d?: string | null) {
  if (!d) return '—';
  const [y, m, day] = d.slice(0, 10).split('-');
  if (!y || !m || !day) return d;
  return `${day}/${m}/${y}`;
}

function formatMoney(n: number) {
  return n.toLocaleString('vi-VN', { maximumFractionDigits: 0 }) + ' đ';
}

const todayIso = () => new Date().toISOString().slice(0, 10);

export function useProfileLinkedRecords(staffId: string) {
  const [insurances, setInsurances] = useState<InsuranceInfo[]>([]);
  const [certificates, setCertificates] = useState<Certificate[]>([]);
  const [researchWorks, setResearchWorks] = useState<ResearchWork[]>([]);
  const [experiences, setExperiences] = useState<Experience[]>([]);

  const reload = useCallback(async () => {
    const [ins, certs, research, exps] = await Promise.all([
      insuranceApi.getAll({ staffId }),
      certificatesApi.getAll({ staffId }),
      researchWorksApi.getAll({ staffId }),
      experiencesApi.getAll({ staffId }),
    ]);
    setInsurances(ins);
    setCertificates(certs);
    setResearchWorks(research);
    setExperiences(exps);
  }, [staffId]);

  useEffect(() => {
    void reload().catch(() => {
      setInsurances([]);
      setCertificates([]);
      setResearchWorks([]);
      setExperiences([]);
    });
  }, [reload]);

  return { insurances, certificates, researchWorks, experiences, reload };
}

export function LinkedHrPreview({
  kind,
  insurances,
  certificates,
  researchWorks,
  experiences,
  emptyHint,
}: {
  kind: LinkedHrKind;
  insurances: InsuranceInfo[];
  certificates: Certificate[];
  researchWorks: ResearchWork[];
  experiences: Experience[];
  emptyHint: string;
}) {
  if (kind === 'insurance') {
    if (insurances.length === 0) return <p className="resume-empty">{emptyHint}</p>;
    return (
      <ul className="resume-entry-list">
        {insurances.map(i => (
          <li key={i.id} className="resume-entry">
            <div className="resume-entry-top">
              <p className="resume-entry-title">{i.insuranceTypeLabel}</p>
              <span className="resume-entry-period">
                {formatDate(i.startDate)} – {i.endDate ? formatDate(i.endDate) : 'Hiện tại'}
              </span>
            </div>
            <p className="resume-entry-org">{i.insuranceNumber} · {i.statusLabel}</p>
            <ul>
              <li>{i.provider || '—'}</li>
              <li>Lương đóng: {formatMoney(i.salaryBase)}</li>
            </ul>
          </li>
        ))}
      </ul>
    );
  }

  if (kind === 'certificates') {
    if (certificates.length === 0) return <p className="resume-empty">{emptyHint}</p>;
    return (
      <ul className="resume-entry-list">
        {certificates.map(c => (
          <li key={c.id} className="resume-entry">
            <div className="resume-entry-top">
              <p className="resume-entry-title">{c.certificateName}</p>
              <span className="resume-entry-period">
                {formatDate(c.issuedDate)}
                {c.expiryDate ? ` – ${formatDate(c.expiryDate)}` : ''}
              </span>
            </div>
            <p className="resume-entry-org">{c.certificateNumber} · {c.certificateTypeLabel}</p>
            <ul>
              <li>{c.issuedBy || '—'}</li>
              {c.isExpiringSoon && <li className="text-amber-700">Sắp hết hạn</li>}
              {c.isExpired && <li className="text-red-600">Đã hết hạn</li>}
            </ul>
          </li>
        ))}
      </ul>
    );
  }

  if (kind === 'research') {
    if (researchWorks.length === 0) return <p className="resume-empty">{emptyHint}</p>;
    return (
      <ul className="resume-entry-list">
        {researchWorks.map(r => (
          <li key={r.id} className="resume-entry">
            <div className="resume-entry-top">
              <p className="resume-entry-title">{r.title}</p>
              <span className="resume-entry-period">{formatDate(r.publishedDate)}</span>
            </div>
            <p className="resume-entry-org">{r.researchTypeLabel}{r.role ? ` · ${r.role}` : ''}</p>
            <ul>
              {r.organization && <li>{r.organization}</li>}
              {r.description && <li>{r.description}</li>}
            </ul>
          </li>
        ))}
      </ul>
    );
  }

  // experiences
  if (experiences.length === 0) return <p className="resume-empty">{emptyHint}</p>;
  return (
    <ul className="resume-entry-list">
      {experiences.map(e => (
        <li key={e.id} className="resume-entry">
          <div className="resume-entry-top">
            <p className="resume-entry-title">{e.position}</p>
            <span className="resume-entry-period">
              {formatDate(e.startDate)} – {e.isCurrent ? 'Hiện tại' : formatDate(e.endDate)}
            </span>
          </div>
          <p className="resume-entry-org">{e.workplace}</p>
          <ul>
            {e.icuExperienceYears > 0 && <li>Kinh nghiệm ICU: {e.icuExperienceYears} năm</li>}
            {e.description && <li>{e.description}</li>}
          </ul>
        </li>
      ))}
    </ul>
  );
}

type Props = {
  staffId: string;
  staffName: string;
  canManage: boolean;
  active: LinkedHrKind | null;
  onClose: () => void;
  insurances: InsuranceInfo[];
  certificates: Certificate[];
  researchWorks: ResearchWork[];
  experiences: Experience[];
  onChanged: () => Promise<void>;
};

export function ProfileLinkedRecordsModals({
  staffId,
  staffName,
  canManage,
  active,
  onClose,
  insurances,
  certificates,
  researchWorks,
  experiences,
  onChanged,
}: Props) {
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<{ kind: LinkedHrKind; id: string; label: string } | null>(null);

  const [editingInsurance, setEditingInsurance] = useState<InsuranceInfo | null>(null);
  const [insuranceForm, setInsuranceForm] = useState({
    insuranceNumber: '',
    insuranceType: 1,
    provider: '',
    startDate: todayIso(),
    endDate: '',
    salaryBase: '0',
    status: 1,
  });

  const [editingCert, setEditingCert] = useState<Certificate | null>(null);
  const [certForm, setCertForm] = useState({
    certificateName: '',
    certificateNumber: '',
    certificateType: 1,
    issuedBy: '',
    issuedDate: todayIso(),
    expiryDate: '',
    fileUrl: '',
  });

  const [editingResearch, setEditingResearch] = useState<ResearchWork | null>(null);
  const [researchForm, setResearchForm] = useState({
    title: '',
    researchType: 1,
    role: '',
    organization: '',
    publishedDate: '',
    description: '',
    fileUrl: '',
  });

  const [editingExp, setEditingExp] = useState<Experience | null>(null);
  const [expForm, setExpForm] = useState({
    workplace: '',
    position: '',
    icuExperienceYears: '0',
    startDate: todayIso(),
    endDate: '',
    isCurrent: false,
    description: '',
  });

  useEffect(() => {
    if (!active) return;
    setError(null);
    setEditingInsurance(null);
    setEditingCert(null);
    setEditingResearch(null);
    setEditingExp(null);
    setInsuranceForm({
      insuranceNumber: '',
      insuranceType: 1,
      provider: '',
      startDate: todayIso(),
      endDate: '',
      salaryBase: '0',
      status: 1,
    });
    setCertForm({
      certificateName: '',
      certificateNumber: '',
      certificateType: 1,
      issuedBy: '',
      issuedDate: todayIso(),
      expiryDate: '',
      fileUrl: '',
    });
    setResearchForm({
      title: '',
      researchType: 1,
      role: '',
      organization: '',
      publishedDate: '',
      description: '',
      fileUrl: '',
    });
    setExpForm({
      workplace: '',
      position: '',
      icuExperienceYears: '0',
      startDate: todayIso(),
      endDate: '',
      isCurrent: false,
      description: '',
    });
  }, [active]);

  const titleOf = (kind: LinkedHrKind) =>
    ({
      insurance: 'Bảo hiểm',
      certificates: 'Chứng chỉ',
      research: 'Công trình nghiên cứu',
      experiences: 'Kinh nghiệm làm việc',
    })[kind];

  const saveInsurance = async () => {
    setSaving(true);
    setError(null);
    try {
      const payload: CreateInsuranceRequest = {
        staffId,
        insuranceNumber: insuranceForm.insuranceNumber,
        insuranceType: insuranceForm.insuranceType,
        provider: insuranceForm.provider,
        startDate: insuranceForm.startDate,
        endDate: insuranceForm.endDate || null,
        salaryBase: Number(insuranceForm.salaryBase) || 0,
        status: insuranceForm.status,
      };
      if (editingInsurance) await insuranceApi.update(editingInsurance.id, payload);
      else await insuranceApi.create(payload);
      setEditingInsurance(null);
      await onChanged();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Lưu thất bại');
    } finally {
      setSaving(false);
    }
  };

  const saveCert = async () => {
    setSaving(true);
    setError(null);
    try {
      const payload: CreateCertificateRequest = {
        staffId,
        certificateName: certForm.certificateName,
        certificateNumber: certForm.certificateNumber,
        certificateType: certForm.certificateType,
        issuedBy: certForm.issuedBy,
        issuedDate: certForm.issuedDate,
        expiryDate: certForm.expiryDate || null,
        fileUrl: certForm.fileUrl || null,
      };
      if (editingCert) await certificatesApi.update(editingCert.id, payload);
      else await certificatesApi.create(payload);
      setEditingCert(null);
      await onChanged();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Lưu thất bại');
    } finally {
      setSaving(false);
    }
  };

  const saveResearch = async () => {
    setSaving(true);
    setError(null);
    try {
      const payload: CreateResearchWorkRequest = {
        staffId,
        title: researchForm.title,
        researchType: researchForm.researchType,
        role: researchForm.role,
        organization: researchForm.organization,
        publishedDate: researchForm.publishedDate || null,
        description: researchForm.description,
        fileUrl: researchForm.fileUrl || null,
      };
      if (editingResearch) await researchWorksApi.update(editingResearch.id, payload);
      else await researchWorksApi.create(payload);
      setEditingResearch(null);
      await onChanged();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Lưu thất bại');
    } finally {
      setSaving(false);
    }
  };

  const saveExp = async () => {
    setSaving(true);
    setError(null);
    try {
      const payload: CreateExperienceRequest = {
        staffId,
        workplace: expForm.workplace,
        position: expForm.position,
        icuExperienceYears: Number(expForm.icuExperienceYears) || 0,
        startDate: expForm.startDate,
        endDate: expForm.isCurrent ? null : (expForm.endDate || null),
        description: expForm.description,
      };
      if (editingExp) await experiencesApi.update(editingExp.id, payload);
      else await experiencesApi.create(payload);
      setEditingExp(null);
      await onChanged();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Lưu thất bại');
    } finally {
      setSaving(false);
    }
  };

  const confirmDelete = async () => {
    if (!deleteTarget) return;
    if (deleteTarget.kind === 'insurance') await insuranceApi.delete(deleteTarget.id);
    if (deleteTarget.kind === 'certificates') await certificatesApi.delete(deleteTarget.id);
    if (deleteTarget.kind === 'research') await researchWorksApi.delete(deleteTarget.id);
    if (deleteTarget.kind === 'experiences') await experiencesApi.delete(deleteTarget.id);
    setDeleteTarget(null);
    await onChanged();
  };

  if (!active) return null;

  return (
    <>
      <Modal
        open
        onClose={onClose}
        title={titleOf(active)}
        description={`Gắn với hồ sơ ${staffName}`}
        size="xl"
      >
        <div className="max-h-[70vh] space-y-4 overflow-y-auto pr-1">
          {error && <div className="alert-error">{error}</div>}

          {canManage && active === 'insurance' && (
            <div className="rounded-xl border border-slate-200 p-3">
              <p className="mb-2 text-xs font-semibold uppercase tracking-wide text-slate-400">
                {editingInsurance ? 'Sửa bảo hiểm' : 'Thêm bảo hiểm'}
              </p>
              <div className="grid gap-2 sm:grid-cols-2">
                <input className="admin-input font-mono" placeholder="Số BH" value={insuranceForm.insuranceNumber}
                  onChange={e => setInsuranceForm(f => ({ ...f, insuranceNumber: e.target.value.toUpperCase() }))} />
                <select className="admin-input" value={insuranceForm.insuranceType}
                  onChange={e => setInsuranceForm(f => ({ ...f, insuranceType: Number(e.target.value) }))}>
                  {INSURANCE_TYPES.map(t => <option key={t.value} value={t.value}>{t.label}</option>)}
                </select>
                <input className="admin-input" placeholder="Đơn vị BH" value={insuranceForm.provider}
                  onChange={e => setInsuranceForm(f => ({ ...f, provider: e.target.value }))} />
                <select className="admin-input" value={insuranceForm.status}
                  onChange={e => setInsuranceForm(f => ({ ...f, status: Number(e.target.value) }))}>
                  {INSURANCE_STATUS.map(s => <option key={s.value} value={s.value}>{s.label}</option>)}
                </select>
                <input type="date" className="admin-input" value={insuranceForm.startDate}
                  onChange={e => setInsuranceForm(f => ({ ...f, startDate: e.target.value }))} />
                <input type="date" className="admin-input" value={insuranceForm.endDate}
                  onChange={e => setInsuranceForm(f => ({ ...f, endDate: e.target.value }))} />
                <input type="number" className="admin-input" placeholder="Lương đóng" value={insuranceForm.salaryBase}
                  onChange={e => setInsuranceForm(f => ({ ...f, salaryBase: e.target.value }))} />
              </div>
              <div className="mt-2 flex gap-2">
                <button type="button" className="admin-btn-primary !py-1.5 !text-xs"
                  disabled={saving || !insuranceForm.insuranceNumber}
                  onClick={() => void saveInsurance()}>
                  <FontAwesomeIcon icon={editingInsurance ? faPenToSquare : faPlus} />
                  {saving ? 'Đang lưu...' : editingInsurance ? 'Cập nhật' : 'Thêm'}
                </button>
                {editingInsurance && (
                  <button type="button" className="admin-btn-secondary !py-1.5 !text-xs"
                    onClick={() => setEditingInsurance(null)}>Hủy sửa</button>
                )}
              </div>
            </div>
          )}

          {canManage && active === 'certificates' && (
            <div className="rounded-xl border border-slate-200 p-3">
              <p className="mb-2 text-xs font-semibold uppercase tracking-wide text-slate-400">
                {editingCert ? 'Sửa chứng chỉ' : 'Thêm chứng chỉ'}
              </p>
              <div className="grid gap-2 sm:grid-cols-2">
                <input className="admin-input font-mono" placeholder="Số hiệu" value={certForm.certificateNumber}
                  onChange={e => setCertForm(f => ({ ...f, certificateNumber: e.target.value.toUpperCase() }))} />
                <select className="admin-input" value={certForm.certificateType}
                  onChange={e => setCertForm(f => ({ ...f, certificateType: Number(e.target.value) }))}>
                  {CERTIFICATE_TYPES.map(t => <option key={t.value} value={t.value}>{t.label}</option>)}
                </select>
                <input className="admin-input sm:col-span-2" placeholder="Tên chứng chỉ" value={certForm.certificateName}
                  onChange={e => setCertForm(f => ({ ...f, certificateName: e.target.value }))} />
                <input className="admin-input" placeholder="Đơn vị cấp" value={certForm.issuedBy}
                  onChange={e => setCertForm(f => ({ ...f, issuedBy: e.target.value }))} />
                <input className="admin-input" placeholder="URL file" value={certForm.fileUrl}
                  onChange={e => setCertForm(f => ({ ...f, fileUrl: e.target.value }))} />
                <input type="date" className="admin-input" value={certForm.issuedDate}
                  onChange={e => setCertForm(f => ({ ...f, issuedDate: e.target.value }))} />
                <input type="date" className="admin-input" value={certForm.expiryDate}
                  onChange={e => setCertForm(f => ({ ...f, expiryDate: e.target.value }))} />
              </div>
              <div className="mt-2 flex gap-2">
                <button type="button" className="admin-btn-primary !py-1.5 !text-xs"
                  disabled={saving || !certForm.certificateNumber || !certForm.certificateName}
                  onClick={() => void saveCert()}>
                  <FontAwesomeIcon icon={editingCert ? faPenToSquare : faPlus} />
                  {saving ? 'Đang lưu...' : editingCert ? 'Cập nhật' : 'Thêm'}
                </button>
                {editingCert && (
                  <button type="button" className="admin-btn-secondary !py-1.5 !text-xs"
                    onClick={() => setEditingCert(null)}>Hủy sửa</button>
                )}
              </div>
            </div>
          )}

          {canManage && active === 'research' && (
            <div className="rounded-xl border border-slate-200 p-3">
              <p className="mb-2 text-xs font-semibold uppercase tracking-wide text-slate-400">
                {editingResearch ? 'Sửa công trình' : 'Thêm công trình'}
              </p>
              <div className="grid gap-2 sm:grid-cols-2">
                <input className="admin-input sm:col-span-2" placeholder="Tên công trình" value={researchForm.title}
                  onChange={e => setResearchForm(f => ({ ...f, title: e.target.value }))} />
                <select className="admin-input" value={researchForm.researchType}
                  onChange={e => setResearchForm(f => ({ ...f, researchType: Number(e.target.value) }))}>
                  {RESEARCH_TYPES.map(t => <option key={t.value} value={t.value}>{t.label}</option>)}
                </select>
                <input className="admin-input" placeholder="Vai trò" value={researchForm.role}
                  onChange={e => setResearchForm(f => ({ ...f, role: e.target.value }))} />
                <input className="admin-input" placeholder="Cơ quan / tạp chí" value={researchForm.organization}
                  onChange={e => setResearchForm(f => ({ ...f, organization: e.target.value }))} />
                <input type="date" className="admin-input" value={researchForm.publishedDate}
                  onChange={e => setResearchForm(f => ({ ...f, publishedDate: e.target.value }))} />
                <input className="admin-input sm:col-span-2" placeholder="URL file" value={researchForm.fileUrl}
                  onChange={e => setResearchForm(f => ({ ...f, fileUrl: e.target.value }))} />
                <textarea className="admin-input min-h-[64px] sm:col-span-2" placeholder="Mô tả"
                  value={researchForm.description}
                  onChange={e => setResearchForm(f => ({ ...f, description: e.target.value }))} />
              </div>
              <div className="mt-2 flex gap-2">
                <button type="button" className="admin-btn-primary !py-1.5 !text-xs"
                  disabled={saving || !researchForm.title}
                  onClick={() => void saveResearch()}>
                  <FontAwesomeIcon icon={editingResearch ? faPenToSquare : faPlus} />
                  {saving ? 'Đang lưu...' : editingResearch ? 'Cập nhật' : 'Thêm'}
                </button>
                {editingResearch && (
                  <button type="button" className="admin-btn-secondary !py-1.5 !text-xs"
                    onClick={() => setEditingResearch(null)}>Hủy sửa</button>
                )}
              </div>
            </div>
          )}

          {canManage && active === 'experiences' && (
            <div className="rounded-xl border border-slate-200 p-3">
              <p className="mb-2 text-xs font-semibold uppercase tracking-wide text-slate-400">
                {editingExp ? 'Sửa kinh nghiệm' : 'Thêm kinh nghiệm'}
              </p>
              <div className="grid gap-2 sm:grid-cols-2">
                <input className="admin-input" placeholder="Nơi làm việc" value={expForm.workplace}
                  onChange={e => setExpForm(f => ({ ...f, workplace: e.target.value }))} />
                <input className="admin-input" placeholder="Chức vụ" value={expForm.position}
                  onChange={e => setExpForm(f => ({ ...f, position: e.target.value }))} />
                <input type="number" className="admin-input" placeholder="ICU (năm)" value={expForm.icuExperienceYears}
                  onChange={e => setExpForm(f => ({ ...f, icuExperienceYears: e.target.value }))} />
                <input type="date" className="admin-input" value={expForm.startDate}
                  onChange={e => setExpForm(f => ({ ...f, startDate: e.target.value }))} />
                <input type="date" className="admin-input" value={expForm.endDate} disabled={expForm.isCurrent}
                  onChange={e => setExpForm(f => ({ ...f, endDate: e.target.value, isCurrent: false }))} />
                <label className="flex items-center gap-2 text-xs text-slate-600">
                  <input type="checkbox" checked={expForm.isCurrent}
                    onChange={e => setExpForm(f => ({
                      ...f,
                      isCurrent: e.target.checked,
                      endDate: e.target.checked ? '' : f.endDate,
                    }))} />
                  Đang làm việc
                </label>
                <textarea className="admin-input min-h-[64px] sm:col-span-2" placeholder="Mô tả"
                  value={expForm.description}
                  onChange={e => setExpForm(f => ({ ...f, description: e.target.value }))} />
              </div>
              <div className="mt-2 flex gap-2">
                <button type="button" className="admin-btn-primary !py-1.5 !text-xs"
                  disabled={saving || !expForm.workplace || !expForm.position}
                  onClick={() => void saveExp()}>
                  <FontAwesomeIcon icon={editingExp ? faPenToSquare : faPlus} />
                  {saving ? 'Đang lưu...' : editingExp ? 'Cập nhật' : 'Thêm'}
                </button>
                {editingExp && (
                  <button type="button" className="admin-btn-secondary !py-1.5 !text-xs"
                    onClick={() => setEditingExp(null)}>Hủy sửa</button>
                )}
              </div>
            </div>
          )}

          <ul className="space-y-2">
            {active === 'insurance' && insurances.length === 0 && <li className="resume-empty">Chưa có bảo hiểm</li>}
            {active === 'insurance' && insurances.map(i => (
              <li key={i.id} className="rounded-xl border border-slate-200 bg-slate-50/80 p-3">
                <div className="flex items-start justify-between gap-2">
                  <div>
                    <p className="flex items-center gap-1.5 font-semibold text-slate-800">
                      <FontAwesomeIcon icon={faShieldHalved} className="text-emerald-600" />
                      {i.insuranceTypeLabel} · {i.insuranceNumber}
                    </p>
                    <p className="text-sm text-slate-600">{i.provider} · {i.statusLabel}</p>
                  </div>
                  {canManage && (
                    <div className="flex gap-1">
                      <button type="button" className="admin-btn-icon" onClick={() => {
                        setEditingInsurance(i);
                        setInsuranceForm({
                          insuranceNumber: i.insuranceNumber,
                          insuranceType: i.insuranceType,
                          provider: i.provider ?? '',
                          startDate: i.startDate.slice(0, 10),
                          endDate: i.endDate?.slice(0, 10) ?? '',
                          salaryBase: String(i.salaryBase),
                          status: i.status,
                        });
                      }}>
                        <FontAwesomeIcon icon={faPenToSquare} />
                      </button>
                      <button type="button" className="admin-btn-icon text-red-500"
                        onClick={() => setDeleteTarget({ kind: 'insurance', id: i.id, label: i.insuranceNumber })}>
                        <FontAwesomeIcon icon={faTrashCan} />
                      </button>
                    </div>
                  )}
                </div>
              </li>
            ))}

            {active === 'certificates' && certificates.length === 0 && <li className="resume-empty">Chưa có chứng chỉ</li>}
            {active === 'certificates' && certificates.map(c => (
              <li key={c.id} className="rounded-xl border border-slate-200 bg-slate-50/80 p-3">
                <div className="flex items-start justify-between gap-2">
                  <div>
                    <p className="flex items-center gap-1.5 font-semibold text-slate-800">
                      <FontAwesomeIcon icon={faAward} className="text-indigo-600" />
                      {c.certificateName}
                    </p>
                    <p className="text-sm text-slate-600">{c.certificateNumber} · {c.certificateTypeLabel}</p>
                  </div>
                  {canManage && (
                    <div className="flex gap-1">
                      <button type="button" className="admin-btn-icon" onClick={() => {
                        setEditingCert(c);
                        setCertForm({
                          certificateName: c.certificateName,
                          certificateNumber: c.certificateNumber,
                          certificateType: c.certificateType,
                          issuedBy: c.issuedBy ?? '',
                          issuedDate: c.issuedDate.slice(0, 10),
                          expiryDate: c.expiryDate?.slice(0, 10) ?? '',
                          fileUrl: c.fileUrl ?? '',
                        });
                      }}>
                        <FontAwesomeIcon icon={faPenToSquare} />
                      </button>
                      <button type="button" className="admin-btn-icon text-red-500"
                        onClick={() => setDeleteTarget({ kind: 'certificates', id: c.id, label: c.certificateName })}>
                        <FontAwesomeIcon icon={faTrashCan} />
                      </button>
                    </div>
                  )}
                </div>
              </li>
            ))}

            {active === 'research' && researchWorks.length === 0 && <li className="resume-empty">Chưa có công trình</li>}
            {active === 'research' && researchWorks.map(r => (
              <li key={r.id} className="rounded-xl border border-slate-200 bg-slate-50/80 p-3">
                <div className="flex items-start justify-between gap-2">
                  <div>
                    <p className="flex items-center gap-1.5 font-semibold text-slate-800">
                      <FontAwesomeIcon icon={faFlask} className="text-violet-600" />
                      {r.title}
                    </p>
                    <p className="text-sm text-slate-600">{r.researchTypeLabel}{r.role ? ` · ${r.role}` : ''}</p>
                  </div>
                  {canManage && (
                    <div className="flex gap-1">
                      <button type="button" className="admin-btn-icon" onClick={() => {
                        setEditingResearch(r);
                        setResearchForm({
                          title: r.title,
                          researchType: r.researchType,
                          role: r.role ?? '',
                          organization: r.organization ?? '',
                          publishedDate: r.publishedDate?.slice(0, 10) ?? '',
                          description: r.description ?? '',
                          fileUrl: r.fileUrl ?? '',
                        });
                      }}>
                        <FontAwesomeIcon icon={faPenToSquare} />
                      </button>
                      <button type="button" className="admin-btn-icon text-red-500"
                        onClick={() => setDeleteTarget({ kind: 'research', id: r.id, label: r.title })}>
                        <FontAwesomeIcon icon={faTrashCan} />
                      </button>
                    </div>
                  )}
                </div>
              </li>
            ))}

            {active === 'experiences' && experiences.length === 0 && <li className="resume-empty">Chưa có kinh nghiệm</li>}
            {active === 'experiences' && experiences.map(e => (
              <li key={e.id} className="rounded-xl border border-slate-200 bg-slate-50/80 p-3">
                <div className="flex items-start justify-between gap-2">
                  <div>
                    <p className="font-semibold text-slate-800">{e.position}</p>
                    <p className="text-sm text-slate-600">{e.workplace}</p>
                  </div>
                  {canManage && (
                    <div className="flex gap-1">
                      <button type="button" className="admin-btn-icon" onClick={() => {
                        setEditingExp(e);
                        setExpForm({
                          workplace: e.workplace,
                          position: e.position,
                          icuExperienceYears: String(e.icuExperienceYears),
                          startDate: e.startDate.slice(0, 10),
                          endDate: e.endDate?.slice(0, 10) ?? '',
                          isCurrent: e.isCurrent,
                          description: e.description ?? '',
                        });
                      }}>
                        <FontAwesomeIcon icon={faPenToSquare} />
                      </button>
                      <button type="button" className="admin-btn-icon text-red-500"
                        onClick={() => setDeleteTarget({ kind: 'experiences', id: e.id, label: e.workplace })}>
                        <FontAwesomeIcon icon={faTrashCan} />
                      </button>
                    </div>
                  )}
                </div>
              </li>
            ))}
          </ul>

          <div className="flex justify-end pt-1">
            <button type="button" className="admin-btn-secondary" onClick={onClose}>Đóng</button>
          </div>
        </div>
      </Modal>

      <ConfirmDialog
        open={deleteTarget !== null}
        onClose={() => setDeleteTarget(null)}
        onConfirm={confirmDelete}
        title="Xóa bản ghi"
        message={`Xóa "${deleteTarget?.label}" khỏi hồ sơ này?`}
        confirmText="Xóa"
        variant="danger"
      />
    </>
  );
}

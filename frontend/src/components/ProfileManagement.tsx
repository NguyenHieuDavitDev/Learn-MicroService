import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react';
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import {
  faArrowLeft,
  faIdCard,
  faImage,
  faPenToSquare,
  faSpinner,
  faTrash,
  faUser,
} from '@fortawesome/free-solid-svg-icons';
import { useAuth } from '../context/AuthContext';
import { usePagedList } from '../hooks/usePagedList';
import { resolveMediaUrl } from '../services/apiClient';
import { userProfilesApi } from '../services/userProfilesApi';
import type { ExportFormat } from '../types/paging';
import type { Gender, MaritalStatus, UpsertUserProfileRequest, UserProfile } from '../types/userProfile';
import { GENDER_LABELS, MARITAL_LABELS } from '../types/userProfile';
import { ProfileCvView } from './ProfileCvView';
import { DataToolbar } from './ui/DataToolbar';
import { ImportModal } from './ui/ImportModal';
import { Modal } from './ui/Modal';
import { Pagination } from './ui/Pagination';

type FormState = UpsertUserProfileRequest;

const emptyForm = (): FormState => ({
  fullName: '',
  dateOfBirth: '',
  gender: 0,
  identityNumber: '',
  identityIssuedDate: '',
  identityIssuedPlace: '',
  phoneNumber: '',
  email: '',
  address: '',
  provinceCode: '',
  wardCode: '',
  nationality: 'Việt Nam',
  ethnicity: '',
  religion: '',
  maritalStatus: 0,
  avatarUrl: '',
});

function toForm(p: UserProfile): FormState {
  return {
    fullName: p.fullName ?? '',
    dateOfBirth: p.dateOfBirth ?? '',
    gender: (p.gender ?? 0) as Gender,
    identityNumber: p.identityNumber ?? '',
    identityIssuedDate: p.identityIssuedDate ?? '',
    identityIssuedPlace: p.identityIssuedPlace ?? '',
    phoneNumber: p.phoneNumber ?? '',
    email: p.email ?? '',
    address: p.address ?? '',
    provinceCode: p.provinceCode ?? '',
    wardCode: p.wardCode ?? '',
    nationality: p.nationality ?? 'Việt Nam',
    ethnicity: p.ethnicity ?? '',
    religion: p.religion ?? '',
    maritalStatus: (p.maritalStatus ?? 0) as MaritalStatus,
    avatarUrl: p.avatarUrl ?? '',
  };
}

function cleanPayload(form: FormState): UpsertUserProfileRequest {
  const blank = (v?: string | null) => (v && v.trim() ? v.trim() : null);
  return {
    fullName: form.fullName.trim(),
    dateOfBirth: blank(form.dateOfBirth),
    gender: form.gender,
    identityNumber: blank(form.identityNumber),
    identityIssuedDate: blank(form.identityIssuedDate),
    identityIssuedPlace: blank(form.identityIssuedPlace),
    phoneNumber: blank(form.phoneNumber),
    email: blank(form.email),
    address: blank(form.address),
    provinceCode: blank(form.provinceCode),
    wardCode: blank(form.wardCode),
    nationality: blank(form.nationality),
    ethnicity: blank(form.ethnicity),
    religion: blank(form.religion),
    maritalStatus: form.maritalStatus,
    avatarUrl: blank(form.avatarUrl),
  };
}

export function ProfileManagement() {
  const { user, canManageUsers } = useAuth();
  const {
    items: profiles, page, q, totalPages, totalCount, loading: profilesLoading, error: profilesError,
    setPage, setSearch, reload: reloadProfiles,
  } = usePagedList(userProfilesApi.getPaged);
  const [mine, setMine] = useState<UserProfile | null>(null);
  const [selected, setSelected] = useState<UserProfile | null>(null);
  const [loadingMine, setLoadingMine] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [modalOpen, setModalOpen] = useState(false);
  const [importOpen, setImportOpen] = useState(false);
  const [editingUserId, setEditingUserId] = useState<string | null>(null);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [saving, setSaving] = useState(false);
  const [uploadingAvatar, setUploadingAvatar] = useState(false);
  const fileInputRef = useRef<HTMLInputElement>(null);

  const applyUpdatedProfile = (updated: UserProfile) => {
    setSelected(prev => (prev?.id === updated.id || prev?.userId === updated.userId ? updated : prev));
    if (updated.userId === user?.id) setMine(updated);
    void reloadProfiles();
    setForm(toForm(updated));
  };

  const loadMine = useCallback(async () => {
    setLoadingMine(true);
    setError(null);
    try {
      const my = await userProfilesApi.getMine();
      setMine(my);
      if (!canManageUsers) setSelected(my);
      else setSelected(prev => prev ?? my);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Không tải được hồ sơ');
    } finally {
      setLoadingMine(false);
    }
  }, [canManageUsers]);

  useEffect(() => { void loadMine(); }, [loadMine]);

  useEffect(() => {
    if (profilesError) setError(profilesError);
  }, [profilesError]);

  const load = async () => {
    await Promise.all([loadMine(), reloadProfiles()]);
  };

  const loading = loadingMine || (canManageUsers && profilesLoading);

  const openEdit = (profile: UserProfile) => {
    setEditingUserId(profile.userId);
    setForm(toForm(profile));
    setModalOpen(true);
  };

  const handleSave = async () => {
    if (!editingUserId) return;
    setSaving(true);
    setError(null);
    try {
      const payload = cleanPayload(form);
      const updated = editingUserId === user?.id
        ? await userProfilesApi.upsertMine(payload)
        : await userProfilesApi.upsertByUserId(editingUserId, payload);
      setModalOpen(false);
      await load();
      setSelected(updated);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Lưu hồ sơ thất bại');
    } finally {
      setSaving(false);
    }
  };

  const handleAvatarPick = async (file: File | null) => {
    if (!file || !editingUserId) return;
    if (!file.type.startsWith('image/')) {
      setError('Vui lòng chọn file ảnh');
      return;
    }
    if (file.size > 2 * 1024 * 1024) {
      setError('Ảnh tối đa 2 MB');
      return;
    }

    setUploadingAvatar(true);
    setError(null);
    try {
      const target = editingUserId === user?.id ? 'me' : editingUserId;
      const updated = await userProfilesApi.uploadAvatar(target, file);
      applyUpdatedProfile(updated);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Tải ảnh thất bại');
    } finally {
      setUploadingAvatar(false);
      if (fileInputRef.current) fileInputRef.current.value = '';
    }
  };

  const handleRemoveAvatar = async () => {
    if (!editingUserId) return;
    setUploadingAvatar(true);
    setError(null);
    try {
      const target = editingUserId === user?.id ? 'me' : editingUserId;
      const updated = await userProfilesApi.removeAvatar(target);
      applyUpdatedProfile(updated);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Xóa ảnh thất bại');
    } finally {
      setUploadingAvatar(false);
    }
  };

  const set = <K extends keyof FormState>(key: K, value: FormState[K]) =>
    setForm(f => ({ ...f, [key]: value }));

  const viewing = selected ?? mine;
  const avatarPreview = resolveMediaUrl(form.avatarUrl);

  return (
    <div className="space-y-5">
      {canManageUsers && (
        <div className="admin-card">
          <div className="admin-card-body">
            <DataToolbar
              title="Danh sách hồ sơ nhân sự"
              description="Tìm và chọn hồ sơ để xem / chỉnh sửa CV"
              search={q}
              onSearchChange={setSearch}
              searchPlaceholder="Tìm theo họ tên, email, username..."
              canImportExport={canManageUsers}
              onImport={() => setImportOpen(true)}
              onExport={(format: ExportFormat) => void userProfilesApi.exportFile(format, q || undefined)}
              onDownloadTemplate={(format: ExportFormat) => void userProfilesApi.downloadTemplate(format)}
            />
            {!profilesLoading && (
              <>
                <div className="flex gap-2 overflow-x-auto pb-1">
                  {profiles.map(p => {
                    const active = viewing?.id === p.id;
                    const initials = p.fullName.split(' ').slice(-2).map(w => w[0]).join('').toUpperCase();
                    const thumb = resolveMediaUrl(p.avatarUrl);
                    return (
                      <button
                        key={p.id}
                        type="button"
                        className={`cv-profile-card min-w-[160px] ${active ? 'cv-profile-card--active' : ''}`}
                        onClick={() => setSelected(p)}
                      >
                        <div className="flex items-center gap-2.5">
                          <span className="flex h-9 w-9 shrink-0 items-center justify-center overflow-hidden rounded-xl bg-[#1c2b3a] text-xs font-semibold text-white">
                            {thumb ? (
                              <img src={thumb} alt="" className="h-full w-full object-cover" />
                            ) : (
                              initials || <FontAwesomeIcon icon={faUser} />
                            )}
                          </span>
                          <div className="min-w-0 text-left">
                            <p className="truncate text-sm font-semibold text-slate-800">{p.fullName}</p>
                            <p className="truncate text-[11px] text-slate-400">@{p.username ?? '—'}</p>
                          </div>
                        </div>
                      </button>
                    );
                  })}
                </div>
                <Pagination page={page} totalPages={totalPages} totalCount={totalCount} onPageChange={setPage} />
              </>
            )}
          </div>
        </div>
      )}

      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="flex items-center gap-2 text-sm font-semibold text-slate-800">
            <FontAwesomeIcon icon={faIdCard} className="text-teal-700" />
            Hồ sơ CV nhân sự
          </h2>
          <p className="mt-0.5 text-xs text-slate-400">
            Nhấn vào CV để sửa mọi thông tin · bảo hiểm · chứng chỉ · kinh nghiệm · NCKH · hợp đồng
          </p>
        </div>
        {viewing && (
          <button type="button" onClick={() => openEdit(viewing)} className="admin-btn-primary">
            <FontAwesomeIcon icon={faPenToSquare} className="h-3.5 w-3.5" />
            Sửa thông tin
          </button>
        )}
      </div>

      {error && !modalOpen && <div className="alert-error">{error}</div>}

      {loading ? (
        <div className="flex justify-center py-20 text-slate-400">
          <FontAwesomeIcon icon={faSpinner} spin className="h-8 w-8" />
        </div>
      ) : (
        <>
          {viewing ? (
            <div>
              {canManageUsers && viewing.userId !== user?.id && (
                <button
                  type="button"
                  className="mb-3 inline-flex items-center gap-1.5 text-xs text-slate-500 hover:text-teal-700"
                  onClick={() => mine && setSelected(mine)}
                >
                  <FontAwesomeIcon icon={faArrowLeft} />
                  Về hồ sơ của tôi
                </button>
              )}
              <ProfileCvView
                profile={viewing}
                canEditLayout={canManageUsers || viewing.userId === user?.id}
                canAssignContracts={canManageUsers}
                canManageLinked={canManageUsers || viewing.userId === user?.id}
                onEditPersonalInfo={() => openEdit(viewing)}
                onProfileUpdated={p => {
                  setSelected(p);
                  if (p.userId === user?.id) setMine(p);
                  void reloadProfiles();
                }}
              />
            </div>
          ) : (
            <p className="py-16 text-center text-sm text-slate-400">Chưa có hồ sơ</p>
          )}
        </>
      )}

      <ImportModal
        open={importOpen}
        onClose={() => setImportOpen(false)}
        title="Import hồ sơ nhân sự"
        onUpload={async file => {
          const result = await userProfilesApi.importFile(file);
          await load();
          return result;
        }}
      />

      <Modal
        open={modalOpen}
        onClose={() => setModalOpen(false)}
        title="Cập nhật hồ sơ nhân sự"
        description="Thông tin hiển thị trên CV"
        size="xl"
      >
        <div className="space-y-4">
          {error && modalOpen && <div className="alert-error">{error}</div>}

          <div className="flex flex-col items-center gap-3 rounded-xl border border-slate-200 bg-slate-50/80 p-4 sm:flex-row sm:items-start">
            <div className="flex h-24 w-24 shrink-0 items-center justify-center overflow-hidden rounded-full border-2 border-white bg-[#1c2b3a] text-2xl font-semibold text-white shadow">
              {avatarPreview ? (
                <img src={avatarPreview} alt="" className="h-full w-full object-cover" />
              ) : (
                <FontAwesomeIcon icon={faUser} />
              )}
            </div>
            <div className="min-w-0 flex-1 text-center sm:text-left">
              <p className="text-sm font-semibold text-slate-800">Ảnh đại diện</p>
              <p className="mt-0.5 text-xs text-slate-500">JPEG, PNG, WebP hoặc GIF · tối đa 2 MB</p>
              <div className="mt-3 flex flex-wrap justify-center gap-2 sm:justify-start">
                <input
                  ref={fileInputRef}
                  type="file"
                  accept="image/jpeg,image/png,image/webp,image/gif"
                  className="hidden"
                  onChange={e => void handleAvatarPick(e.target.files?.[0] ?? null)}
                />
                <button
                  type="button"
                  className="admin-btn-primary"
                  disabled={uploadingAvatar}
                  onClick={() => fileInputRef.current?.click()}
                >
                  <FontAwesomeIcon icon={uploadingAvatar ? faSpinner : faImage} spin={uploadingAvatar} className="h-3.5 w-3.5" />
                  {uploadingAvatar ? 'Đang tải...' : 'Chọn ảnh'}
                </button>
                {form.avatarUrl && (
                  <button
                    type="button"
                    className="admin-btn-secondary text-red-600"
                    disabled={uploadingAvatar}
                    onClick={() => void handleRemoveAvatar()}
                  >
                    <FontAwesomeIcon icon={faTrash} className="h-3.5 w-3.5" />
                    Xóa ảnh
                  </button>
                )}
              </div>
            </div>
          </div>

          <div className="grid gap-3 sm:grid-cols-2">
            <Field label="Họ tên *">
              <input className="admin-input" value={form.fullName} onChange={e => set('fullName', e.target.value)} />
            </Field>
            <Field label="Email">
              <input type="email" className="admin-input" value={form.email ?? ''} onChange={e => set('email', e.target.value)} />
            </Field>
            <Field label="Số điện thoại">
              <input className="admin-input" value={form.phoneNumber ?? ''} onChange={e => set('phoneNumber', e.target.value)} />
            </Field>
            <Field label="Ngày sinh">
              <input type="date" className="admin-input" value={form.dateOfBirth ?? ''} onChange={e => set('dateOfBirth', e.target.value)} />
            </Field>
            <Field label="Giới tính">
              <select className="admin-input" value={form.gender} onChange={e => set('gender', Number(e.target.value) as Gender)}>
                {(Object.entries(GENDER_LABELS) as [string, string][]).map(([k, v]) => (
                  <option key={k} value={k}>{v}</option>
                ))}
              </select>
            </Field>
            <Field label="Tình trạng hôn nhân">
              <select className="admin-input" value={form.maritalStatus} onChange={e => set('maritalStatus', Number(e.target.value) as MaritalStatus)}>
                {(Object.entries(MARITAL_LABELS) as [string, string][]).map(([k, v]) => (
                  <option key={k} value={k}>{v}</option>
                ))}
              </select>
            </Field>
            <Field label="CCCD/CMND">
              <input className="admin-input" value={form.identityNumber ?? ''} onChange={e => set('identityNumber', e.target.value)} />
            </Field>
            <Field label="Ngày cấp CCCD">
              <input type="date" className="admin-input" value={form.identityIssuedDate ?? ''} onChange={e => set('identityIssuedDate', e.target.value)} />
            </Field>
            <Field label="Nơi cấp CCCD">
              <input className="admin-input" value={form.identityIssuedPlace ?? ''} onChange={e => set('identityIssuedPlace', e.target.value)} />
            </Field>
            <Field label="Quốc tịch">
              <input className="admin-input" value={form.nationality ?? ''} onChange={e => set('nationality', e.target.value)} />
            </Field>
            <Field label="Dân tộc">
              <input className="admin-input" value={form.ethnicity ?? ''} onChange={e => set('ethnicity', e.target.value)} />
            </Field>
            <Field label="Tôn giáo">
              <input className="admin-input" value={form.religion ?? ''} onChange={e => set('religion', e.target.value)} />
            </Field>
            <Field label="Mã tỉnh/thành">
              <input className="admin-input" value={form.provinceCode ?? ''} onChange={e => set('provinceCode', e.target.value)} />
            </Field>
            <Field label="Mã phường/xã">
              <input className="admin-input" value={form.wardCode ?? ''} onChange={e => set('wardCode', e.target.value)} />
            </Field>
            <Field label="Địa chỉ">
              <input className="admin-input" value={form.address ?? ''} onChange={e => set('address', e.target.value)} />
            </Field>
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <button type="button" onClick={() => setModalOpen(false)} className="admin-btn-secondary">Hủy</button>
            <button type="button" onClick={() => void handleSave()} disabled={saving} className="admin-btn-primary">
              {saving ? 'Đang lưu...' : 'Lưu hồ sơ'}
            </button>
          </div>
        </div>
      </Modal>
    </div>
  );
}

function Field({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div>
      <label className="admin-label">{label}</label>
      {children}
    </div>
  );
}

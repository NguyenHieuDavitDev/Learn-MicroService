import { FontAwesomeIcon } from '@fortawesome/react-fontawesome';
import type { IconDefinition } from '@fortawesome/fontawesome-svg-core';

interface Props {
  icon: IconDefinition;
  title: string;
  description?: string;
  accent?: 'blue' | 'violet' | 'amber' | 'slate';
}

const accentMap = {
  blue: 'bg-indigo-50 text-indigo-400',
  violet: 'bg-violet-50 text-violet-400',
  amber: 'bg-amber-50 text-amber-400',
  slate: 'bg-slate-100 text-slate-300',
};

export function EmptyState({ icon, title, description, accent = 'slate' }: Props) {
  return (
    <div className="flex flex-col items-center justify-center gap-4 py-16 text-center">
      <div className={`flex h-16 w-16 items-center justify-center rounded-2xl ${accentMap[accent]}`}>
        <FontAwesomeIcon icon={icon} className="h-7 w-7" />
      </div>
      <div>
        <p className="text-sm font-semibold text-slate-700">{title}</p>
        {description && (
          <p className="mt-1 max-w-xs text-xs leading-relaxed text-slate-400">{description}</p>
        )}
      </div>
    </div>
  );
}

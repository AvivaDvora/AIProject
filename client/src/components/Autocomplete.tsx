import { useMemo, useState } from 'react';

export interface AutocompleteOption {
  id: number;
  label: string;
}

interface AutocompleteProps {
  options: AutocompleteOption[];
  value: number | null;
  onChange: (id: number | null) => void;
  placeholder?: string;
  disabled?: boolean;
}

export function Autocomplete({ options, value, onChange, placeholder, disabled }: AutocompleteProps) {
  const [query, setQuery] = useState('');
  const [open, setOpen] = useState(false);

  const selected = options.find((o) => o.id === value) ?? null;

  const filtered = useMemo(() => {
    const q = query.trim();
    if (!q) return options;
    return options.filter((o) => o.label.includes(q));
  }, [options, query]);

  return (
    <div className="autocomplete">
      <input
        type="text"
        disabled={disabled}
        placeholder={placeholder ?? 'חפש...'}
        value={open ? query : selected?.label ?? ''}
        onFocus={() => {
          setOpen(true);
          setQuery('');
        }}
        onBlur={() => setTimeout(() => setOpen(false), 150)}
        onChange={(e) => setQuery(e.target.value)}
      />
      {open && (
        <ul className="autocomplete-list">
          {filtered.length === 0 && <li className="autocomplete-empty">אין תוצאות</li>}
          {filtered.map((o) => (
            <li
              key={o.id}
              className={o.id === value ? 'selected' : ''}
              onMouseDown={() => {
                onChange(o.id);
                setOpen(false);
              }}
            >
              {o.label}
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

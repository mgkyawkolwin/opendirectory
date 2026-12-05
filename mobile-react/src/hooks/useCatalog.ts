import { useMemo } from 'react';
import { useQuery } from '@tanstack/react-query';
import { catalogApi } from '@/api/endpoints';
import { localizedName } from '@/i18n';
import { usePreferences } from '@/store/preferences';
import type { SelectOption } from '@/components/SelectSheet';

const DAY = 24 * 60 * 60 * 1000;

export function useCategories() {
  return useQuery({ queryKey: ['categories'], queryFn: catalogApi.categories, staleTime: DAY });
}

export function useCountries() {
  return useQuery({ queryKey: ['countries'], queryFn: catalogApi.countries, staleTime: DAY });
}

/** Category options for sheets, localized to the active language. `allLabel` adds a leading "all" entry. */
export function useCategoryOptions(allLabel?: string): SelectOption[] {
  const { data } = useCategories();
  const language = usePreferences((s) => s.language);
  return useMemo(() => {
    const options = (data ?? []).map((c) => ({ value: c.id, label: localizedName(c, language) }));
    return allLabel ? [{ value: '', label: allLabel }, ...options] : options;
  }, [data, language, allLabel]);
}

export function useCountryOptions(allLabel?: string): SelectOption[] {
  const { data } = useCountries();
  const language = usePreferences((s) => s.language);
  return useMemo(() => {
    const options = (data ?? []).map((c) => ({ value: c.code, label: localizedName(c, language) }));
    return allLabel ? [{ value: '', label: allLabel }, ...options] : options;
  }, [data, language, allLabel]);
}

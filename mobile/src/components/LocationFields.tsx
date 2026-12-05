import React from 'react';
import { useTranslation } from 'react-i18next';
import { useCountryOptions } from '@/hooks/useCatalog';
import { SelectField } from './SelectSheet';
import { TextField } from './TextField';

interface Props {
  countryCode: string;
  state: string;
  city: string;
  onCountryChange: (value: string) => void;
  onStateChange: (value: string) => void;
  onCityChange: (value: string) => void;
  /** Prefix for the test ids, e.g. "register" gives "register-country". */
  testIDPrefix: string;
}

/** Optional country, state / division and city / town / village inputs used by the account forms. */
export function LocationFields({ countryCode, state, city, onCountryChange, onStateChange, onCityChange, testIDPrefix }: Props) {
  const { t } = useTranslation();
  const countryOptions = useCountryOptions(t('common.notSet'));
  const optional = (label: string) => `${label} (${t('common.optional')})`;

  return (
    <>
      <SelectField
        testID={`${testIDPrefix}-country`}
        label={optional(t('auth.country'))}
        title={t('auth.selectCountry')}
        placeholder={t('common.notSet')}
        options={countryOptions}
        value={countryCode}
        onChange={onCountryChange}
        searchable
        searchPlaceholder={t('explore.searchCountry')}
      />
      <TextField testID={`${testIDPrefix}-state`} label={optional(t('auth.stateDivision'))} value={state} onChangeText={onStateChange} maxLength={100} />
      <TextField testID={`${testIDPrefix}-city`} label={optional(t('auth.cityTown'))} value={city} onChangeText={onCityChange} maxLength={100} />
    </>
  );
}

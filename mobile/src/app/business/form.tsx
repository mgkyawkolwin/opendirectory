import React, { useState } from 'react';
import { KeyboardAvoidingView, Platform, ScrollView, StyleSheet } from 'react-native';
import { router, Stack, useLocalSearchParams } from 'expo-router';
import { useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { businessApi } from '@/api/endpoints';
import { ApiError } from '@/api/errors';
import type { BusinessDetail, BusinessInput } from '@/api/types';
import { AppText } from '@/components/AppText';
import { Button } from '@/components/Button';
import { GalleryItem, GalleryUploader } from '@/components/GalleryUploader';
import { ImageUploadField } from '@/components/ImageUploadField';
import { Screen } from '@/components/Layout';
import { SelectField } from '@/components/SelectSheet';
import { ErrorState, Loading } from '@/components/StateViews';
import { TextField } from '@/components/TextField';
import { queryKeys, useBusiness } from '@/hooks/useBusinesses';
import { useCategoryOptions, useCountryOptions } from '@/hooks/useCatalog';
import { useAuth } from '@/store/auth';
import { spacing } from '@/theme';
import { errorMessage, fieldError } from '@/utils/errors';
import { blankToNull, isEmail, isHttpUrl } from '@/utils/validation';
import { alert } from '@/utils/alert';
import { toast } from '@/utils/toast';

interface FormState {
  name: string;
  localName: string;
  categoryId: string;
  countryCode: string;
  city: string;
  state: string;
  mapLocationUrl: string;
  description: string;
  phone: string;
  viberUrl: string;
  telegramUrl: string;
  whatsAppUrl: string;
  lineUrl: string;
  email: string;
  website: string;
  facebookUrl: string;
  instagramUrl: string;
  tiktokUrl: string;
  youtubeUrl: string;
  address: string;
  bannerImageUrl: string;
  logoImageUrl: string;
}

const empty: FormState = {
  name: '',
  localName: '',
  categoryId: '',
  countryCode: '',
  city: '',
  state: '',
  mapLocationUrl: '',
  description: '',
  phone: '',
  viberUrl: '',
  telegramUrl: '',
  whatsAppUrl: '',
  lineUrl: '',
  email: '',
  website: '',
  facebookUrl: '',
  instagramUrl: '',
  tiktokUrl: '',
  youtubeUrl: '',
  address: '',
  bannerImageUrl: '',
  logoImageUrl: '',
};

const fromBusiness = (b: BusinessDetail): FormState => ({
  name: b.name,
  localName: b.localName ?? '',
  categoryId: b.categoryId,
  countryCode: b.countryCode,
  city: b.city ?? '',
  state: b.state ?? '',
  mapLocationUrl: b.mapLocationUrl ?? '',
  description: b.description ?? '',
  phone: b.phone ?? '',
  viberUrl: b.viberUrl ?? '',
  telegramUrl: b.telegramUrl ?? '',
  whatsAppUrl: b.whatsAppUrl ?? '',
  lineUrl: b.lineUrl ?? '',
  email: b.email ?? '',
  website: b.website ?? '',
  facebookUrl: b.facebookUrl ?? '',
  instagramUrl: b.instagramUrl ?? '',
  tiktokUrl: b.tiktokUrl ?? '',
  youtubeUrl: b.youtubeUrl ?? '',
  address: b.address ?? '',
  bannerImageUrl: b.bannerImageUrl ?? '',
  logoImageUrl: b.logoImageUrl ?? '',
});

const galleryFrom = (b: BusinessDetail): GalleryItem[] => (b.galleryImageUrls ?? []).map((url) => ({ value: url, preview: url }));

type Errors = Partial<Record<keyof FormState, string>>;

const SOCIAL_KEYS = ['facebookUrl', 'instagramUrl', 'tiktokUrl', 'youtubeUrl', 'viberUrl', 'telegramUrl', 'whatsAppUrl', 'lineUrl'] as const;

export default function BusinessFormScreen() {
  const { t } = useTranslation();
  const { id } = useLocalSearchParams<{ id?: string }>();
  const editing = !!id;
  const queryClient = useQueryClient();
  const isAdmin = useAuth((s) => s.user?.role === 'Admin');

  const existing = useBusiness(id);
  const categoryOptions = useCategoryOptions();
  const countryOptions = useCountryOptions();

  const [form, setForm] = useState<FormState>(empty);
  const [rowVersion, setRowVersion] = useState(0);
  const [errors, setErrors] = useState<Errors>({});
  const [gallery, setGallery] = useState<GalleryItem[]>([]);
  const [formError, setFormError] = useState<string>();
  const [busy, setBusy] = useState(false);

  // Populate (or re-populate after a version change) the form from the loaded business.
  if (existing.data && existing.data.rowVersion !== rowVersion) {
    setForm(fromBusiness(existing.data));
    setGallery(galleryFrom(existing.data));
    setRowVersion(existing.data.rowVersion);
  }

  const set = <K extends keyof FormState>(key: K) => (value: string) => setForm((f) => ({ ...f, [key]: value }));

  const validate = (): Errors => {
    const next: Errors = {};
    if (!form.name.trim()) next.name = t('form.nameRequired');
    if (!form.categoryId) next.categoryId = t('form.categoryRequired');
    if (!form.countryCode) next.countryCode = t('form.countryRequired');
    if (form.email.trim() && !isEmail(form.email)) next.email = t('form.invalidEmail');
    if (form.website.trim() && !isHttpUrl(form.website)) next.website = t('form.invalidUrl');
    for (const key of SOCIAL_KEYS) {
      if (form[key].trim() && !isHttpUrl(form[key])) next[key] = t('form.invalidUrl');
    }
    if (form.mapLocationUrl.trim() && !isHttpUrl(form.mapLocationUrl)) next.mapLocationUrl = t('form.invalidUrl');
    return next;
  };

  const buildInput = (): BusinessInput => ({
    name: form.name.trim(),
    localName: blankToNull(form.localName),
    categoryId: form.categoryId,
    countryCode: form.countryCode,
    description: blankToNull(form.description),
    phone: blankToNull(form.phone),
    viberUrl: blankToNull(form.viberUrl),
    telegramUrl: blankToNull(form.telegramUrl),
    whatsAppUrl: blankToNull(form.whatsAppUrl),
    lineUrl: blankToNull(form.lineUrl),
    email: blankToNull(form.email),
    website: blankToNull(form.website),
    facebookUrl: blankToNull(form.facebookUrl),
    instagramUrl: blankToNull(form.instagramUrl),
    tiktokUrl: blankToNull(form.tiktokUrl),
    youtubeUrl: blankToNull(form.youtubeUrl),
    address: blankToNull(form.address),
    city: blankToNull(form.city),
    state: blankToNull(form.state),
    mapLocationUrl: blankToNull(form.mapLocationUrl),
    bannerImageUrl: blankToNull(form.bannerImageUrl),
    logoImageUrl: blankToNull(form.logoImageUrl),
    galleryImageUrls: gallery.map((g) => g.value),
  });

  const submit = async () => {
    const next = validate();
    setErrors(next);
    setFormError(undefined);
    if (Object.keys(next).length) return;

    setBusy(true);
    try {
      const saved = editing
        ? await businessApi.update(id as string, { ...buildInput(), rowVersion })
        : await businessApi.create(buildInput());

      queryClient.setQueryData(queryKeys.detail(saved.id), saved);
      await queryClient.invalidateQueries({ queryKey: ['businesses'] });

      const message = editing ? t('form.updated') : saved.status === 'Pending' && !isAdmin ? t('form.createdPending') : t('form.created');
      toast.success(message);
      if (editing) router.back();
      else router.replace(`/business/${saved.id}`);
    } catch (e) {
      if (e instanceof ApiError && e.isConflict && editing) {
        // Optimistic concurrency: someone else saved first. Load their version so the user can review.
        const fresh = await existing.refetch();
        if (fresh.data) {
          setForm(fromBusiness(fresh.data));
          setGallery(galleryFrom(fresh.data));
          setRowVersion(fresh.data.rowVersion);
        }
        toast.error(t('form.conflictMessage'), { title: t('form.conflictTitle') });
      } else {
        setErrors({
          name: fieldError(e, 'name'),
          localName: fieldError(e, 'localName'),
          email: fieldError(e, 'email'),
          website: fieldError(e, 'website'),
          facebookUrl: fieldError(e, 'facebookUrl'),
          instagramUrl: fieldError(e, 'instagramUrl'),
          tiktokUrl: fieldError(e, 'tiktokUrl'),
          youtubeUrl: fieldError(e, 'youtubeUrl'),
          viberUrl: fieldError(e, 'viberUrl'),
          telegramUrl: fieldError(e, 'telegramUrl'),
          whatsAppUrl: fieldError(e, 'whatsAppUrl'),
          lineUrl: fieldError(e, 'lineUrl'),
          mapLocationUrl: fieldError(e, 'mapLocationUrl'),
          bannerImageUrl: fieldError(e, 'bannerImageUrl'),
          logoImageUrl: fieldError(e, 'logoImageUrl'),
        });
        setFormError(errorMessage(e));
      }
    } finally {
      setBusy(false);
    }
  };

  const confirmDelete = () =>
    alert(t('form.deleteTitle'), t('form.deleteMessage'), [
      { text: t('common.cancel'), style: 'cancel' },
      {
        text: t('common.delete'),
        style: 'destructive',
        onPress: async () => {
          try {
            await businessApi.remove(id as string);
            queryClient.removeQueries({ queryKey: queryKeys.detail(id as string) });
            await queryClient.invalidateQueries({ queryKey: ['businesses'] });
            toast.success(t('form.deleted'));
            router.dismissAll();
          } catch (e) {
            setFormError(errorMessage(e));
          }
        },
      },
    ]);

  if (editing && existing.isLoading) {
    return (
      <Screen>
        <Loading />
      </Screen>
    );
  }
  if (editing && existing.isError) {
    return (
      <Screen>
        <ErrorState message={errorMessage(existing.error)} onRetry={() => void existing.refetch()} />
      </Screen>
    );
  }

  return (
    <Screen edges={['left', 'right', 'bottom']}>
      <Stack.Screen options={{ title: editing ? t('titles.editBusiness') : t('titles.addBusiness') }} />
      <KeyboardAvoidingView style={styles.flex} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
        <ScrollView contentContainerStyle={styles.content} keyboardShouldPersistTaps="handled">
          <TextField testID="form-name" label={t('form.name')} value={form.name} onChangeText={set('name')} error={errors.name} maxLength={200} />
          <TextField testID="form-local-name" label={t('form.localName')} value={form.localName} onChangeText={set('localName')} error={errors.localName} maxLength={200} />
          <SelectField
            testID="form-category"
            label={t('form.category')}
            title={t('form.selectCategory')}
            placeholder={t('form.selectCategory')}
            options={categoryOptions}
            value={form.categoryId}
            onChange={set('categoryId')}
            error={errors.categoryId}
            searchable
            searchPlaceholder={t('explore.searchCategory')}
          />
          <SelectField
            testID="form-country"
            label={t('form.country')}
            title={t('form.selectCountry')}
            placeholder={t('form.selectCountry')}
            options={countryOptions}
            value={form.countryCode}
            onChange={set('countryCode')}
            error={errors.countryCode}
            searchable
            searchPlaceholder={t('explore.searchCountry')}
          />
          <TextField label={t('form.city')} value={form.city} onChangeText={set('city')} maxLength={100} />
          <TextField label={t('form.state')} value={form.state} onChangeText={set('state')} maxLength={100} />
          <TextField label={t('form.address')} value={form.address} onChangeText={set('address')} maxLength={500} />
          <TextField label={t('form.mapLocationUrl')} value={form.mapLocationUrl} onChangeText={set('mapLocationUrl')} autoCapitalize="none" keyboardType="url" error={errors.mapLocationUrl} />
          <TextField label={t('form.description')} value={form.description} onChangeText={set('description')} multiline maxLength={4000} />
          <TextField label={t('form.phone')} value={form.phone} onChangeText={set('phone')} keyboardType="phone-pad" maxLength={50} />
          <TextField label={t('form.viber')} value={form.viberUrl} onChangeText={set('viberUrl')} autoCapitalize="none" keyboardType="url" error={errors.viberUrl} />
          <TextField label={t('form.telegram')} value={form.telegramUrl} onChangeText={set('telegramUrl')} autoCapitalize="none" keyboardType="url" error={errors.telegramUrl} />
          <TextField label={t('form.whatsapp')} value={form.whatsAppUrl} onChangeText={set('whatsAppUrl')} autoCapitalize="none" keyboardType="url" error={errors.whatsAppUrl} />
          <TextField label={t('form.line')} value={form.lineUrl} onChangeText={set('lineUrl')} autoCapitalize="none" keyboardType="url" error={errors.lineUrl} />
          <TextField label={t('form.email')} value={form.email} onChangeText={set('email')} autoCapitalize="none" keyboardType="email-address" error={errors.email} />
          <TextField label={t('form.website')} value={form.website} onChangeText={set('website')} autoCapitalize="none" keyboardType="url" error={errors.website} />
          <TextField label={t('form.facebook')} value={form.facebookUrl} onChangeText={set('facebookUrl')} autoCapitalize="none" keyboardType="url" error={errors.facebookUrl} />
          <TextField label={t('form.instagram')} value={form.instagramUrl} onChangeText={set('instagramUrl')} autoCapitalize="none" keyboardType="url" error={errors.instagramUrl} />
          <TextField label={t('form.tiktok')} value={form.tiktokUrl} onChangeText={set('tiktokUrl')} autoCapitalize="none" keyboardType="url" error={errors.tiktokUrl} />
          <TextField label={t('form.youtube')} value={form.youtubeUrl} onChangeText={set('youtubeUrl')} autoCapitalize="none" keyboardType="url" error={errors.youtubeUrl} />
          <ImageUploadField testID="form-banner" label={t('form.headerImage')} kind="Banner" value={form.bannerImageUrl} onChange={set('bannerImageUrl')} />
          <ImageUploadField testID="form-logo" label={t('form.logoImage')} kind="Logo" value={form.logoImageUrl} onChange={set('logoImageUrl')} shape="square" />
          <GalleryUploader testID="form-gallery" items={gallery} onChange={setGallery} />

          {formError ? (
            <AppText tone="danger" style={styles.error} testID="form-error">
              {formError}
            </AppText>
          ) : null}

          <Button testID="form-submit" title={editing ? t('common.save') : t('common.submit')} onPress={() => void submit()} loading={busy} />
          {editing ? <Button testID="form-delete" title={t('common.delete')} icon="trash-outline" variant="danger" onPress={confirmDelete} style={styles.delete} /> : null}
        </ScrollView>
      </KeyboardAvoidingView>
    </Screen>
  );
}

const styles = StyleSheet.create({
  flex: { flex: 1 },
  content: { padding: spacing.lg, paddingBottom: spacing.xxl },
  error: { marginBottom: spacing.md },
  delete: { marginTop: spacing.md },
});

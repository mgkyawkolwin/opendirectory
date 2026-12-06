import React from 'react';
import { Alert } from 'react-native';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen, waitFor } from '@testing-library/react-native';
import { router } from 'expo-router';
import '@/i18n';
import * as endpoints from '@/api/endpoints';
import { request } from '@/api/client';
import type { AppNotification, AuthResponse, Claim } from '@/api/types';
import { ImageGallery } from '@/components/ImageGallery';
import { ToastHost } from '@/components/Toast';
import ClaimsScreen from '@/app/(tabs)/claims';
import NotificationsScreen from '@/app/notifications';
import RegisterScreen from '@/app/register';
import { useAuth } from '@/store/auth';
import { useToasts } from '@/store/toast';
import { alert } from '@/utils/alert';
import { toast } from '@/utils/toast';
import { uploadFiles } from '@/utils/upload';
import { isUsername } from '@/utils/validation';

jest.mock('@/components/SocialButtons', () => ({
  SocialButtons: () => null,
  leaveAuthFlow: jest.fn(),
}));

const wrap = (ui: React.ReactElement) => {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  return render(<QueryClientProvider client={client}>{ui}</QueryClientProvider>);
};

afterEach(() => {
  jest.restoreAllMocks();
  useAuth.setState({ user: null, accessToken: null, refreshToken: null });
});

describe('alert (in-app)', () => {
  beforeEach(() => useToasts.setState({ toasts: [], dialog: null }));

  it('shows a plain message as a toast, never a native alert', () => {
    const spy = jest.spyOn(Alert, 'alert').mockImplementation(() => undefined);
    alert('Saved');
    expect(spy).not.toHaveBeenCalled();
    expect(useToasts.getState().toasts).toEqual([expect.objectContaining({ tone: 'info', message: 'Saved' })]);
  });

  it('uses the title as a heading when there is also a message', () => {
    alert('Title', 'Message');
    expect(useToasts.getState().toasts[0]).toEqual(expect.objectContaining({ title: 'Title', message: 'Message' }));
  });

  it('opens a confirmation dialog when there are several buttons', () => {
    const ok = jest.fn();
    alert('Sign out', 'Sure?', [
      { text: 'Cancel', style: 'cancel' },
      { text: 'Sign out', style: 'destructive', onPress: ok },
    ]);
    expect(useToasts.getState().toasts).toEqual([]);
    expect(useToasts.getState().dialog).toEqual(expect.objectContaining({ title: 'Sign out', message: 'Sure?' }));
    expect(ok).not.toHaveBeenCalled();
  });

  it('renders toasts and runs the toast action', async () => {
    const onPress = jest.fn();
    toast.success('Profile saved.');
    toast.info('Sign in first', { action: { label: 'Sign in', onPress } });
    await render(<ToastHost />);

    expect(screen.getByText('Profile saved.')).toBeTruthy();
    await fireEvent.press(screen.getByTestId('toast-action'));
    expect(onPress).toHaveBeenCalledTimes(1);
    expect(screen.queryByText('Sign in first')).toBeNull();
  });

  it('runs the chosen dialog button and closes the dialog', async () => {
    const ok = jest.fn();
    alert('Delete', 'Really?', [
      { text: 'Cancel', style: 'cancel' },
      { text: 'Delete', style: 'destructive', onPress: ok },
    ]);
    await render(<ToastHost />);

    await fireEvent.press(screen.getByTestId('dialog-destructive-Delete'));
    expect(ok).toHaveBeenCalledTimes(1);
    expect(useToasts.getState().dialog).toBeNull();
  });
});

describe('isUsername', () => {
  it('accepts 3-30 letters, digits, dot, underscore and dash', () => {
    expect(isUsername('mg.kyaw_01')).toBe(true);
    expect(isUsername(' abc ')).toBe(true);
    expect(isUsername('ab')).toBe(false);
    expect(isUsername('has space')).toBe(false);
    expect(isUsername('a@b.com')).toBe(false);
    expect(isUsername('x'.repeat(31))).toBe(false);
  });
});

describe('multipart requests', () => {
  it('sends FormData untouched, without a JSON content type', async () => {
    const fetchMock = jest.fn().mockResolvedValue({ ok: true, status: 200, json: async () => ({ objectName: 'a', signedUrl: 'b' }) });
    (globalThis as { fetch: unknown }).fetch = fetchMock;

    const form = new FormData();
    form.append('kind', 'Gallery');
    await request('/media', { method: 'POST', body: form, anonymous: true });

    const [, init] = fetchMock.mock.calls[0];
    expect(init.body).toBe(form);
    expect(init.headers['Content-Type']).toBeUndefined();
  });
});

describe('uploadFiles', () => {
  it('rejects files above the size limit without calling the API', async () => {
    const upload = jest.spyOn(endpoints.mediaApi, 'upload');
    const outcome = await uploadFiles('Gallery', [{ uri: 'file:///big.jpg', name: 'big.jpg', mimeType: 'image/jpeg', size: 6 * 1024 * 1024 }]);

    expect(upload).not.toHaveBeenCalled();
    expect(outcome.uploaded).toEqual([]);
    expect(outcome.error).toContain('big.jpg');
  });

  it('uploads files in order and stops at the first failure', async () => {
    const upload = jest
      .spyOn(endpoints.mediaApi, 'upload')
      .mockResolvedValueOnce({ objectName: 'one', signedUrl: 'u1' })
      .mockRejectedValueOnce(new Error('boom'));
    const files = ['a', 'b', 'c'].map((n) => ({ uri: `file:///${n}.jpg`, name: `${n}.jpg`, mimeType: 'image/jpeg' }));

    const outcome = await uploadFiles('Gallery', files);

    expect(outcome.uploaded).toEqual([{ objectName: 'one', signedUrl: 'u1' }]);
    expect(outcome.error).toBeTruthy();
    expect(upload).toHaveBeenCalledTimes(2);
  });
});

describe('ImageGallery', () => {
  const images = ['https://img/1.jpg', 'https://img/2.jpg', 'https://img/3.jpg'];

  it('renders equal tiles and opens a viewer with next / previous navigation', async () => {
    await render(<ImageGallery images={images} />);
    // Tiles are laid out once the grid has been measured.
    await fireEvent(screen.getByTestId('gallery-grid'), 'layout', { nativeEvent: { layout: { width: 300, height: 0 } } });

    const tile = await screen.findByTestId('gallery-tile-1');
    await fireEvent.press(tile);
    await fireEvent(screen.getByTestId('gallery-viewer'), 'layout', { nativeEvent: { layout: { width: 320, height: 0 } } });

    expect(await screen.findByText('2 / 3')).toBeTruthy();
    await fireEvent.press(screen.getByTestId('gallery-next'));
    expect(await screen.findByText('3 / 3')).toBeTruthy();
    await fireEvent.press(screen.getByTestId('gallery-next'));
    expect(await screen.findByText('1 / 3')).toBeTruthy();
    await fireEvent.press(screen.getByTestId('gallery-prev'));
    expect(await screen.findByText('3 / 3')).toBeTruthy();
  });
});

describe('Claims tab', () => {
  const claim: Claim = {
    id: 'c1',
    businessId: 'b1',
    businessName: 'Golden Valley',
    businessLogoImageUrl: null,
    userId: 'u1',
    userDisplayName: 'Me',
    userEmail: '',
    status: 'Pending',
    notes: null,
    documentUrls: ['x'],
    reviewNote: null,
    createdAt: '2026-01-01T00:00:00Z',
    updatedAt: '2026-01-01T00:00:00Z',
    reviewedAt: null,
    rowVersion: 1,
  };

  it('asks guests to sign in', async () => {
    await wrap(<ClaimsScreen />);
    expect(await screen.findByTestId('claims-signin')).toBeTruthy();
  });

  it('lists the user claims with their status and opens one', async () => {
    useAuth.setState({
      user: { id: 'u1', email: '', displayName: 'Me', avatarUrl: null, role: 'User', preferredLanguage: 'en', isActive: true, rowVersion: 1 },
    });
    jest.spyOn(endpoints.claimApi, 'list').mockResolvedValue({ items: [claim], page: 1, pageSize: 20, totalCount: 1, hasMore: false });

    await wrap(<ClaimsScreen />);

    expect(await screen.findByText('Golden Valley')).toBeTruthy();
    expect(screen.getByText('Pending review')).toBeTruthy();

    await fireEvent.press(screen.getByTestId('claim-row-c1'));
    expect(router.push).toHaveBeenCalledWith({ pathname: '/claim/[id]', params: { id: 'c1' } });
  });
});

describe('Notifications screen', () => {
  const rejected: AppNotification = {
    id: 'n1',
    type: 'VerificationRejected',
    title: 'Verification request rejected',
    message: 'Your verification request was rejected.',
    reason: 'ID photo is blurry',
    isRead: false,
    createdAt: '2026-01-01T00:00:00Z',
  };

  it('asks guests to sign in', async () => {
    await wrap(<NotificationsScreen />);
    expect(await screen.findByTestId('notifications-signin')).toBeTruthy();
  });

  it('lists messages with a preview and the rejection reason, and opens the detail', async () => {
    useAuth.setState({
      user: { id: 'u1', email: '', displayName: 'Me', avatarUrl: null, role: 'User', preferredLanguage: 'en', isActive: true, rowVersion: 1 },
    });
    jest.spyOn(endpoints.notificationApi, 'list').mockResolvedValue({ items: [rejected], page: 1, pageSize: 20, totalCount: 1, hasMore: false });

    await wrap(<NotificationsScreen />);

    expect(await screen.findByText('Verification request rejected')).toBeTruthy();
    expect(screen.getByText('Your verification request was rejected.')).toBeTruthy();
    expect(screen.getByText(/ID photo is blurry/)).toBeTruthy();
    expect(screen.getByTestId('notification-unread-n1')).toBeTruthy();

    await fireEvent.press(screen.getByTestId('notification-row-n1'));
    expect(router.push).toHaveBeenCalledWith({ pathname: '/notification/[id]', params: { id: 'n1' } });
  });
});

describe('Register screen', () => {
  const response: AuthResponse = {
    accessToken: 'a',
    refreshToken: 'r',
    accessTokenExpiresAt: '2030-01-01T00:00:00Z',
    user: { id: 'u1', email: '', displayName: 'Mg Mg', avatarUrl: null, role: 'User', preferredLanguage: 'en', isActive: true, rowVersion: 1, username: 'mgmg' },
  };

  it('needs only a name, username and password', async () => {
    const register = jest.spyOn(endpoints.authApi, 'register').mockResolvedValue(response);
    jest.spyOn(endpoints.catalogApi, 'countries').mockResolvedValue([]);
    await wrap(<RegisterScreen />);

    await fireEvent.changeText(screen.getByTestId('register-name'), 'Mg Mg');
    await fireEvent.changeText(screen.getByTestId('register-username'), 'mgmg');
    await fireEvent.changeText(screen.getByTestId('register-password'), 'Passw0rd1');
    await fireEvent.press(screen.getByTestId('register-submit'));

    await waitFor(() => expect(register).toHaveBeenCalled());
    expect(register).toHaveBeenCalledWith(
      expect.objectContaining({
        username: 'mgmg',
        displayName: 'Mg Mg',
        password: 'Passw0rd1',
        email: null,
        phone: null,
        address: null,
        state: null,
        city: null,
        countryCode: null,
      }),
    );
  });

  it('does not ask for a profile photo but offers optional location fields', async () => {
    jest.spyOn(endpoints.catalogApi, 'countries').mockResolvedValue([]);
    await wrap(<RegisterScreen />);

    expect(screen.queryByTestId('register-photo')).toBeNull();
    expect(screen.getByText('Display name')).toBeTruthy();
    expect(screen.getByTestId('register-country')).toBeTruthy();
    expect(screen.getByTestId('register-state')).toBeTruthy();
    expect(screen.getByTestId('register-city')).toBeTruthy();
  });

  it('sends the optional location when it is filled in', async () => {
    const register = jest.spyOn(endpoints.authApi, 'register').mockResolvedValue(response);
    jest.spyOn(endpoints.catalogApi, 'countries').mockResolvedValue([]);
    await wrap(<RegisterScreen />);

    await fireEvent.changeText(screen.getByTestId('register-name'), 'Mg Mg');
    await fireEvent.changeText(screen.getByTestId('register-username'), 'mgmg');
    await fireEvent.changeText(screen.getByTestId('register-password'), 'Passw0rd1');
    await fireEvent.changeText(screen.getByTestId('register-state'), 'Yangon');
    await fireEvent.changeText(screen.getByTestId('register-city'), 'Insein');
    await fireEvent.press(screen.getByTestId('register-submit'));

    await waitFor(() => expect(register).toHaveBeenCalled());
    expect(register).toHaveBeenCalledWith(expect.objectContaining({ state: 'Yangon', city: 'Insein', countryCode: null }));
  });

  it('validates the username before calling the API', async () => {
    const register = jest.spyOn(endpoints.authApi, 'register');
    jest.spyOn(endpoints.catalogApi, 'countries').mockResolvedValue([]);
    await wrap(<RegisterScreen />);

    await fireEvent.changeText(screen.getByTestId('register-name'), 'Mg Mg');
    await fireEvent.changeText(screen.getByTestId('register-username'), 'a b');
    await fireEvent.changeText(screen.getByTestId('register-password'), 'Passw0rd1');
    await fireEvent.press(screen.getByTestId('register-submit'));

    expect(await screen.findByText(/Enter a username/)).toBeTruthy();
    expect(register).not.toHaveBeenCalled();
  });
});

import { createNavigationContainerRef, useNavigation } from '@react-navigation/native';
import type { NavigatorScreenParams } from '@react-navigation/native';
import type { BottomTabNavigationProp } from '@react-navigation/bottom-tabs';
import type { NativeStackNavigationProp } from '@react-navigation/native-stack';

export type TabParamList = {
  Home: undefined;
  Explore: { search?: string; categoryId?: string } | undefined;
  Favorites: undefined;
  Profile: undefined;
};

export type RootStackParamList = {
  Tabs: NavigatorScreenParams<TabParamList> | undefined;
  Login: undefined;
  Register: undefined;
  BusinessDetail: { id: string; title?: string };
  BusinessForm: { id?: string } | undefined;
  MyBusinesses: undefined;
  EditProfile: undefined;
};

export const useAppNavigation = () => useNavigation<NativeStackNavigationProp<RootStackParamList>>();
export const useTabNavigation = () => useNavigation<BottomTabNavigationProp<TabParamList>>();

/** Lets non-component code (hooks, helpers) navigate. */
export const navigationRef = createNavigationContainerRef<RootStackParamList>();

/** Leaves the sign-in / register screens after a successful authentication. */
export function leaveAuthFlow() {
  if (navigationRef.isReady()) navigationRef.reset({ index: 0, routes: [{ name: 'Tabs' }] });
}

declare global {
  namespace ReactNavigation {
    interface RootParamList extends RootStackParamList {}
  }
}

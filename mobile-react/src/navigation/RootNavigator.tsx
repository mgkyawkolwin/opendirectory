import React from 'react';
import { DarkTheme, DefaultTheme, NavigationContainer } from '@react-navigation/native';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { createBottomTabNavigator } from '@react-navigation/bottom-tabs';
import { useTranslation } from 'react-i18next';
import { Ionicons, IoniconName } from '@/components/Icon';
import { useTheme } from '@/theme';
import { navigationRef, RootStackParamList, TabParamList } from './types';
import HomeScreen from '@/screens/HomeScreen';
import ExploreScreen from '@/screens/ExploreScreen';
import FavoritesScreen from '@/screens/FavoritesScreen';
import ProfileScreen from '@/screens/ProfileScreen';
import LoginScreen from '@/screens/LoginScreen';
import RegisterScreen from '@/screens/RegisterScreen';
import BusinessDetailScreen from '@/screens/BusinessDetailScreen';
import BusinessFormScreen from '@/screens/BusinessFormScreen';
import MyBusinessesScreen from '@/screens/MyBusinessesScreen';
import EditProfileScreen from '@/screens/EditProfileScreen';

const Stack = createNativeStackNavigator<RootStackParamList>();
const Tab = createBottomTabNavigator<TabParamList>();

const icons: Record<keyof TabParamList, [IoniconName, IoniconName]> = {
  Home: ['home', 'home-outline'],
  Explore: ['search', 'search-outline'],
  Favorites: ['heart', 'heart-outline'],
  Profile: ['person', 'person-outline'],
};

function Tabs() {
  const { t } = useTranslation();
  const { colors } = useTheme();

  return (
    <Tab.Navigator
      screenOptions={({ route }) => ({
        headerStyle: { backgroundColor: colors.surface },
        headerTintColor: colors.text,
        headerTitleStyle: { fontWeight: '700' },
        tabBarActiveTintColor: colors.primary,
        tabBarInactiveTintColor: colors.textSecondary,
        tabBarStyle: { backgroundColor: colors.surface, borderTopColor: colors.border },
        sceneStyle: { backgroundColor: colors.background },
        // eslint-disable-next-line react/no-unstable-nested-components
        tabBarIcon: ({ focused, color, size }) => {
          const [filled, outline] = icons[route.name];
          return <Ionicons name={focused ? filled : outline} size={size} color={color} />;
        },
      })}
    >
      <Tab.Screen name="Home" component={HomeScreen} options={{ title: t('tabs.home'), headerTitle: t('common.appName') }} />
      <Tab.Screen name="Explore" component={ExploreScreen} options={{ title: t('tabs.explore') }} />
      <Tab.Screen name="Favorites" component={FavoritesScreen} options={{ title: t('tabs.favorites') }} />
      <Tab.Screen name="Profile" component={ProfileScreen} options={{ title: t('tabs.profile') }} />
    </Tab.Navigator>
  );
}

export function RootNavigator() {
  const { t } = useTranslation();
  const { colors, isDark } = useTheme();

  const base = isDark ? DarkTheme : DefaultTheme;
  const navTheme = {
    ...base,
    colors: {
      ...base.colors,
      primary: colors.primary,
      background: colors.background,
      card: colors.surface,
      text: colors.text,
      border: colors.border,
    },
  };

  return (
    <NavigationContainer ref={navigationRef} theme={navTheme}>
      <Stack.Navigator
        screenOptions={{
          headerStyle: { backgroundColor: colors.surface },
          headerTintColor: colors.text,
          headerTitleStyle: { fontWeight: '700' },
          contentStyle: { backgroundColor: colors.background },
        }}
      >
        <Stack.Screen name="Tabs" component={Tabs} options={{ headerShown: false }} />
        <Stack.Screen name="Login" component={LoginScreen} options={{ title: t('titles.login'), presentation: 'modal' }} />
        <Stack.Screen name="Register" component={RegisterScreen} options={{ title: t('titles.register') }} />
        <Stack.Screen
          name="BusinessDetail"
          component={BusinessDetailScreen}
          options={({ route }) => ({ title: route.params.title ?? t('titles.business') })}
        />
        <Stack.Screen
          name="BusinessForm"
          component={BusinessFormScreen}
          options={({ route }) => ({ title: route.params?.id ? t('titles.editBusiness') : t('titles.addBusiness') })}
        />
        <Stack.Screen name="MyBusinesses" component={MyBusinessesScreen} options={{ title: t('titles.myBusinesses') }} />
        <Stack.Screen name="EditProfile" component={EditProfileScreen} options={{ title: t('titles.editProfile') }} />
      </Stack.Navigator>
    </NavigationContainer>
  );
}

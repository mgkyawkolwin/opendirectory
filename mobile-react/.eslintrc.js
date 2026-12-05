module.exports = {
  root: true,
  extends: '@react-native',
  rules: {
    'no-void': 'off', // `void promise()` marks intentionally un-awaited calls
    'react-native/no-inline-styles': 'off',
  },
};

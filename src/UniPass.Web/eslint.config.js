import js from '@eslint/js'
import globals from 'globals'
import ts from 'typescript-eslint'
import hooks from 'eslint-plugin-react-hooks'
export default ts.config(
  {
    ignores: [
      'dist',
      'coverage',
      'playwright-report',
      'test-results*',
      'node_modules',
      '.isolated',
    ],
  },
  js.configs.recommended,
  ...ts.configs.recommended,
  {
    files: ['tests/*.cjs'],
    languageOptions: { globals: globals.node },
    rules: { '@typescript-eslint/no-require-imports': 'off' },
  },
  {
    files: ['**/*.{ts,tsx}'],
    languageOptions: { globals: { ...globals.browser, ...globals.node } },
    plugins: { 'react-hooks': hooks },
    rules: { 'react-hooks/rules-of-hooks': 'error', 'react-hooks/exhaustive-deps': 'error' },
  },
)

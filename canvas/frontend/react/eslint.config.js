// Lint du front : règles de structure et de hooks, pas de style (l'éditeur et tsc couvrent le reste).
// Volontairement sans typage (« type-checked ») : tsc --noEmit, déjà dans le build, est plus strict que
// ces règles sur tout ce qui regarde les types.
import js from '@eslint/js';
import tseslint from 'typescript-eslint';
import reactHooks from 'eslint-plugin-react-hooks';

export default tseslint.config(
  { ignores: ['dist/**', 'node_modules/**'] },
  js.configs.recommended,
  ...tseslint.configs.recommended,
  {
    files: ['src/**/*.{ts,tsx}', 'vite.config.ts'],
    plugins: { 'react-hooks': reactHooks },
    rules: {
      ...reactHooks.configs['recommended-latest'].rules,
      // `_` préfixé = placé là pour la forme du callback Fluent (`_: unknown, data`), pas un oubli
      '@typescript-eslint/no-unused-vars': ['error', { argsIgnorePattern: '^_', varsIgnorePattern: '^_', caughtErrorsIgnorePattern: '^_' }],
      // L'entrée principale tire toutes les icônes (18 Mo, que Vite charge en entier en dev) : une famille par import
      'no-restricted-imports': ['error', { paths: [{ name: '@fluentui/react-icons', message: "Importer l'icône depuis sa famille : import { Mic24Filled } from '@fluentui/react-icons/svg/mic'." }] }],
    },
  },
);

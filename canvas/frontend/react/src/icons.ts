// Correspondance nom d'icône → icône Fluent, pour `ModernIcon`, `ModernButton`, la `Toolbar` et les colonnes `ModernDataGrid`,
// en trait (`Regular`, le défaut) ou pleine (`Filled` : `IconStyle`, `ItemIconStyle`). Le contrôle classique `Classic/Icon` a son
// propre atlas (`classic-icons.ts`). Une valeur absente de la table s'affiche par son nom.
import { Add20Filled, Add20Regular } from '@fluentui/react-icons/svg/add';
import { ArrowDownload20Filled, ArrowDownload20Regular } from '@fluentui/react-icons/svg/arrow-download';
import { ArrowUpload20Filled, ArrowUpload20Regular } from '@fluentui/react-icons/svg/arrow-upload';
import { Calendar20Filled, Calendar20Regular } from '@fluentui/react-icons/svg/calendar';
import { Checkmark20Filled, Checkmark20Regular } from '@fluentui/react-icons/svg/checkmark';
import { ChevronDown20Filled, ChevronDown20Regular } from '@fluentui/react-icons/svg/chevron-down';
import { ChevronLeft20Filled, ChevronLeft20Regular } from '@fluentui/react-icons/svg/chevron-left';
import { ChevronRight20Filled, ChevronRight20Regular } from '@fluentui/react-icons/svg/chevron-right';
import { ChevronUp20Filled, ChevronUp20Regular } from '@fluentui/react-icons/svg/chevron-up';
import { Delete20Filled, Delete20Regular } from '@fluentui/react-icons/svg/delete';
import { Dismiss20Filled, Dismiss20Regular } from '@fluentui/react-icons/svg/dismiss';
import { Edit20Filled, Edit20Regular } from '@fluentui/react-icons/svg/edit';
import { Home20Filled, Home20Regular } from '@fluentui/react-icons/svg/home';
import { Info20Filled, Info20Regular } from '@fluentui/react-icons/svg/info';
import { Mail20Filled, Mail20Regular } from '@fluentui/react-icons/svg/mail';
import { Person20Filled, Person20Regular } from '@fluentui/react-icons/svg/person';
import { Phone20Filled, Phone20Regular } from '@fluentui/react-icons/svg/phone';
import { Search20Filled, Search20Regular } from '@fluentui/react-icons/svg/search';
import { Settings20Filled, Settings20Regular } from '@fluentui/react-icons/svg/settings';
import { Star20Filled, Star20Regular } from '@fluentui/react-icons/svg/star';

type Icon = typeof Add20Regular;

const PAIRS: Record<string, [Icon, Icon]> = {
  Add: [Add20Regular, Add20Filled],
  ArrowDown: [ChevronDown20Regular, ChevronDown20Filled],
  ArrowLeft: [ChevronLeft20Regular, ChevronLeft20Filled],
  ArrowRight: [ChevronRight20Regular, ChevronRight20Filled],
  ArrowUp: [ChevronUp20Regular, ChevronUp20Filled],
  CalendarBlank: [Calendar20Regular, Calendar20Filled],
  Cancel: [Dismiss20Regular, Dismiss20Filled],
  Check: [Checkmark20Regular, Checkmark20Filled],
  ChevronDown: [ChevronDown20Regular, ChevronDown20Filled],
  ChevronLeft: [ChevronLeft20Regular, ChevronLeft20Filled],
  ChevronRight: [ChevronRight20Regular, ChevronRight20Filled],
  ChevronUp: [ChevronUp20Regular, ChevronUp20Filled],
  Delete: [Delete20Regular, Delete20Filled],
  Download: [ArrowDownload20Regular, ArrowDownload20Filled],
  Edit: [Edit20Regular, Edit20Filled],
  Home: [Home20Regular, Home20Filled],
  Info: [Info20Regular, Info20Filled],
  Information: [Info20Regular, Info20Filled],
  Mail: [Mail20Regular, Mail20Filled],
  No: [Dismiss20Regular, Dismiss20Filled],
  User: [Person20Regular, Person20Filled],
  Phone: [Phone20Regular, Phone20Filled],
  Search: [Search20Regular, Search20Filled],
  Setting: [Settings20Regular, Settings20Filled],
  Star: [Star20Regular, Star20Filled],
  Success: [Checkmark20Regular, Checkmark20Filled],
  Upload: [ArrowUpload20Regular, ArrowUpload20Filled],
  Yes: [Checkmark20Regular, Checkmark20Filled],
};

/** Icônes en trait, par nom. */
export const CLASSIC_ICONS: Record<string, Icon> = Object.fromEntries(Object.entries(PAIRS).map(([name, [regular]]) => [name, regular]));

/** Icône d'un nom, en trait ou pleine ; `undefined` hors table. */
export const fluentIcon = (name: string, filled: boolean): Icon | undefined => PAIRS[name]?.[filled ? 1 : 0];

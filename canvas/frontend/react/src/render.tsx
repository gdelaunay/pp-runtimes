import { memo, useCallback, useMemo, type CSSProperties, type ReactElement, type ReactNode } from 'react';
import { ScreenTransitionHost } from './transition';
import { GalleryView } from './views/classic/gallery';
import { DataCardView, FormView } from './views/classic/form';
import { CheckBoxView, ToggleView } from './views/classic/toggles';
import { SliderView } from './views/classic/slider';
import { AudioView, VideoView } from './views/classic/playback';
import { AddMediaView, AttachmentsView, LookupView } from './views/classic/media';
import { BarcodeReaderView, BarcodeView, CameraView, MicrophoneView } from './views/classic/camera';
import { PenInputView } from './views/classic/pen';
import { PDFViewerView } from './views/classic/pdf';
import { BarChartView, LegendView, LineChartView, PieChartView } from './views/classic/charts';
import { ViewIn3DView } from './views/view-3d';
import { RichTextEditorView } from './views/classic/richtext';
import { DatePickerView } from './views/classic/datepicker';
import { ComboBoxView, DropDownView, ListBoxView, RadioView, RatingView } from './views/classic/choices';
import { ArrowView, CircleView, HexagonView, OctagonView, PartialCircleView, PentagonView, StarView, TriangleView } from './views/classic/shapes';
import { DataGridView, DataTableColumnView, DataTableView } from './views/classic/datatable';
import { ModernDataGridColumnView, ModernDataGridView } from './views/modern-grid';
import { ModernAttachmentsView } from './views/modern-attachments';
import { ButtonView, FluidGridView, GroupContainerView, HtmlViewerView, IconView, ImageView, LabelView, RectangleView, ScreenView, TextView, TimerView } from './views/classic';
import {
  ModernAvatarView,
  ModernAvatarGroupView,
  ModernBadgeView,
  ModernButtonView,
  ModernCardView,
  ModernCardGalleryView,
  ModernCheckboxView,
  ModernComboboxView,
  ModernDatePickerView,
  ModernDropdownView,
  ModernIconView,
  ModernInformationButtonView,
  ModernLinkView,
  ModernMetricCardView,
  ModernNumberInputView,
  ModernPersonaView,
  ModernProgressBarView,
  ModernRadioView,
  ModernRatingView,
  ModernSliderView,
  ModernSpinnerView,
  ModernTabListView,
  ModernTextView,
  ModernTextInputView,
  ModernToggleView,
} from './views/modern';
import { BreadcrumbView, HeaderView, InteractiveTextView, SpinButtonView, TableView, ToolbarView } from './views/fluent-v9';
import { GeolocationView } from './views/geolocation';
import { DataWedgeScannerView, NativePdfViewerView, NativePenInputView } from './views/mobile';
import { AnnotateInMRView, MeasureInMRView, ViewInMRView, ViewShapeInMRView } from './views/mixed-reality';
import { targetKey } from './keys';
import type { ViewProps } from './views/view';
import { tr } from './i18n';
import type { ScreenElement } from './protocol';
import { useStatus, useTarget } from './runtime';
import { bool, num } from './style';

/**
 * Type de contrôle du catalogue → composant. Exporté pour le test qui vérifie que chaque clé est bien un
 * type du catalogue : le front ne lit pas le catalogue à l'exécution, mais ses noms à la écriture.
 */
export const REGISTRY: Record<string, (props: ViewProps) => ReactElement | null> = {
  // famille Classic du catalogue (une vue sans Fluent : les propriétés résolues par le moteur en CSS)
  Screen: ScreenView,
  Label: LabelView,
  'Classic/Button': ButtonView,
  'Classic/TextInput': TextView,
  'Classic/Icon': IconView,
  Image: ImageView,
  Rectangle: RectangleView,
  HtmlViewer: HtmlViewerView,
  'Classic/CheckBox': CheckBoxView,
  'Classic/Toggle': ToggleView,
  'Classic/Radio': RadioView,
  Rating: RatingView,
  'Classic/Slider': SliderView,
  Timer: TimerView,
  Audio: AudioView,
  Video: VideoView,
  ListBox: ListBoxView,
  'Classic/DropDown': DropDownView,
  'Classic/DatePicker': DatePickerView,
  'Classic/ComboBox': ComboBoxView,
  Lookup: LookupView,
  Attachments: AttachmentsView,
  AddMedia: AddMediaView,
  BarcodeReader: BarcodeReaderView,
  Camera: CameraView,
  Microphone: MicrophoneView,
  PenInput: PenInputView,
  PDFViewer: PDFViewerView,
  ViewIn3D: ViewIn3DView,
  BarChart: BarChartView,
  LineChart: LineChartView,
  PieChart: PieChartView,
  Legend: LegendView,
  RichTextEditor: RichTextEditorView,
  NativePenInput: NativePenInputView,
  NativePdfViewer: NativePdfViewerView,
  Geolocation: GeolocationView,
  Barcode: BarcodeView,
  Circle: CircleView,
  Arrow: ArrowView,
  Triangle: TriangleView,
  PartialCircle: PartialCircleView,
  Star: StarView,
  Octagon: OctagonView,
  Pentagon: PentagonView,
  Hexagon: HexagonView,
  GroupContainer: GroupContainerView,
  FluidGrid: FluidGridView,
  Gallery: GalleryView,
  DataTable: DataTableView,
  DataTableColumn: DataTableColumnView,
  DataGrid: DataGridView,
  ModernDataGrid: ModernDataGridView,
  ModernDataGridColumn: ModernDataGridColumnView,
  Form: FormView,
  FormViewer: FormView,
  DataCard: DataCardView,
  TypedDataCard: DataCardView,
  // famille React : les contrôles `Modern*`, un composant Fluent v9 par vue
  ModernButton: ModernButtonView,
  ModernTextInput: ModernTextInputView,
  ModernCheckbox: ModernCheckboxView,
  ModernToggle: ModernToggleView,
  ModernDropdown: ModernDropdownView,
  ModernCombobox: ModernComboboxView,
  ModernRadio: ModernRadioView,
  ModernSlider: ModernSliderView,
  ModernText: ModernTextView,
  ModernSpinner: ModernSpinnerView,
  ModernProgressBar: ModernProgressBarView,
  ModernBadge: ModernBadgeView,
  ModernRating: ModernRatingView,
  ModernTabList: ModernTabListView,
  ModernIcon: ModernIconView,
  ModernNumberInput: ModernNumberInputView,
  ModernDatePicker: ModernDatePickerView,
  ModernCard: ModernCardView,
  ModernCardGallery: ModernCardGalleryView,
  ModernMetricCard: ModernMetricCardView,
  ModernLink: ModernLinkView,
  ModernInformationButton: ModernInformationButtonView,
  ModernAvatar: ModernAvatarView,
  ModernAvatarGroup: ModernAvatarGroupView,
  ModernPersona: ModernPersonaView,
  ModernAttachments: ModernAttachmentsView,
  // famille FluentV9 : les briques Fluent importées telles quelles ; `Switch` reprend la vue de
  // `ModernToggle` (mêmes propriétés publiées : Checked, Label, DisplayMode)
  Switch: ModernToggleView,
  Table: TableView,
  Header: HeaderView,
  InteractiveText: InteractiveTextView,
  Breadcrumb: BreadcrumbView,
  Toolbar: ToolbarView,
  SpinButton: SpinButtonView,
  // famille Mobile : le comportement du player web relevé (DataWedgeScanner ne montre rien)
  DataWedgeScanner: DataWedgeScannerView,
  // famille MixedReality : boutons bleus, bandeau jaune au clic (posé par le moteur)
  ViewInMR: ViewInMRView,
  ViewShapeInMR: ViewShapeInMRView,
  MeasureInMR: MeasureInMRView,
  AnnotateInMR: AnnotateInMRView,
};

/**
 * Contrôles gardés au catalogue pour typer les formules des apps qui en contiennent, sans rendu prévu
 * (legacy que Studio n'insère plus, service externe ou licence premium — [support](../../docs/fr/support.md#non-rendu)).
 * Exporté pour le test qui les vérifie face au catalogue, comme `REGISTRY`.
 */
export const UNSUPPORTED = new Set([
  'Classic/StreamVideo', 'PowerVirtualAgentsChat', 'SalesNavigatorAccount', 'SalesNavigatorLead', 'FormsPro',
  'IoTDeviceManager', 'ObjectDetector', 'Chatbot', 'Copilot', 'CopilotAnswer', 'SpeechControl', 'EntityForm',
  'PowerBI', 'StreamVideo', 'Map', 'AddressInput', 'BusinessCardReader', 'ReceiptProcessor', 'FormProcessor', 'TextRecognizer',
]);

const NO_ROWS: string[] = [];
const NO_CHILDREN: ScreenElement[] = [];

// Enfants par parent, calculés une fois par arbre (écran ou définition de composant).
const childIndex = new WeakMap<ScreenElement[], Map<string, ScreenElement[]>>();

function childrenOf(elements: ScreenElement[], parent: string): ScreenElement[] {
  let index = childIndex.get(elements);
  if (!index) {
    index = new Map();
    for (const el of elements) {
      if (el.parent === null) continue;
      const list = index.get(el.parent);
      if (list) list.push(el);
      else index.set(el.parent, [el]);
    }
    childIndex.set(elements, index);
  }
  return index.get(parent) ?? NO_CHILDREN;
}

interface NodeProps {
  el: ScreenElement;
  /** Arbre où chercher les enfants : l'écran, ou la définition du composant englobant. */
  tree: ScreenElement[];
  instance: string | null;
  rows: string[];
}

export const ControlNode = memo(function ControlNode({ el, tree, instance, rows }: NodeProps): ReactNode {
  const components = useStatus((s) => s.screen?.components);
  // La cible du contrôle (avec ses lignes) est aussi son `id` DOM, la cible de ses événements et la
  // clef de ses valeurs : le composant ne peut lire que ce qui est là (voir `Target`, `runtime.tsx`).
  const id = targetKey({ instance, control: el.name, rows });
  const found = useTarget(id);
  // Enfant d'un conteneur grille : il remplit sa cellule, `AutoHeight` y est sans effet (relevé : texte coupé)
  const inGrid = tree.find((e) => e.name === el.parent)?.variant === 'GridLayout';
  const target = useMemo(
    () => (inGrid ? { ...found, read: (p: string) => (p === 'AutoHeight' ? false : found.read(p)) } : found),
    [found, inGrid],
  );
  const { read } = target;
  // Galerie : ses enfants forment le modèle, rendu ligne par ligne avec l'identité de la ligne
  const template = useCallback(
    (row: string) =>
      childrenOf(tree, el.name).map((child) => (
        <ControlNode key={child.name} el={child} tree={tree} instance={instance} rows={[...rows, row]} />
      )),
    [tree, el.name, instance, rows],
  );

  if (bool(read('Visible')) === false) return null;

  const box: CSSProperties = {
    position: 'absolute',
    left: num(read('X')) ?? 0,
    top: num(read('Y')) ?? 0,
    width: num(read('Width')),
    height: num(read('Height')),
  };

  if (el.control === 'CanvasComponent') {
    const definition = (el.component && components?.[el.component]) || NO_CHILDREN;
    const path = instance ? `${instance}/${el.name}` : el.name;
    return (
      <div id={id} style={{ ...box, overflow: 'hidden' }}>
        {childrenOf(definition, el.component ?? '').map((child) => (
          <ControlNode key={child.name} el={child} tree={definition} instance={path} rows={rows} />
        ))}
      </div>
    );
  }

  const View = el.control ? REGISTRY[el.control] : undefined;
  if (!View) return <NotRendered el={el} id={id} box={box} />;

  if (el.control === 'Gallery') return <View id={id} name={el.name} box={box} template={template} variant={el.variant} {...target} />;
  const children = childrenOf(tree, el.name).map((child) => (
    <ControlNode key={child.name} el={child} tree={tree} instance={instance} rows={rows} />
  ));
  // Table de données : ses colonnes rendues hors ligne (en-têtes), et par ligne (cellules)
  if (el.control === 'DataTable' || el.control === 'DataGrid' || el.control === 'ModernDataGrid' || el.control === 'Table') return <View id={id} name={el.name} box={box} template={template} children={children} {...target} />;
  return <View id={id} name={el.name} box={box} children={children} metadataKey={el.metadataKey} variant={el.variant} {...target} />;
});

/** Contrôle pas encore rendu, ou type inconnu : son emprise, annotée. Non supporté : un encart le dit. */
function NotRendered({ el, id, box }: { el: ScreenElement; id: string; box: CSSProperties }): ReactElement {
  const unsupported = el.control !== null && UNSUPPORTED.has(el.control);
  return (
    <div
      id={id}
      style={{
        ...box,
        border: '1px dashed #a0a0a0',
        color: '#7a7a7a',
        background: '#fafafa',
        fontFamily: 'sans-serif',
        fontSize: 11,
        padding: 2,
        overflow: 'hidden',
      }}
    >
      {unsupported ? tr`Le composant ${el.control} n’est pas supporté pour le moment` : <>{el.name} · {el.control ?? tr`type inconnu`}</>}
    </div>
  );
}

/** Écran courant : racine de l'arbre publié par le runtime. */
export function CurrentScreen(): ReactNode {
  const screen = useStatus((s) => s.screen);
  const transition = useStatus((s) => s.transition);
  const root = screen?.elements.find((el) => el.parent === null);
  return (
    <ScreenTransitionHost screen={screen?.name ?? null} transition={transition}>
      {screen && root ? <ControlNode el={root} tree={screen.elements} instance={null} rows={NO_ROWS} /> : null}
    </ScreenTransitionHost>
  );
}

// Modèle d'une canvas app pour le moteur Power Fx (engine/Model.cs) : éléments (App, écrans, contrôles) avec
// leurs propriétés typées d'après reference/, formules, sources de données de app.msapr, enums du catalogue.
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { isMap, isSeq, isScalar } from 'yaml';
import { loadCatalog } from './catalog.mjs';
import { parseYaml, walk } from './yaml.mjs';
import { readZipEntry } from './zip.mjs';

// Propriétés de l'App lisibles hors catalogue (App.Width…)
const APP_OUTPUTS = { Width: 'Number', Height: 'Number', Size: 'Number', DesignWidth: 'Number', DesignHeight: 'Number', Theme: 'Record' };

const keyOf = (pair) => String(pair.key?.value ?? pair.key);
const pairs = (map) => (isMap(map) ? map.items : []);

// Type d'une propriété pour le moteur : nom du catalogue, Enum:<nom> pour un enum
const typeOf = (def) => (def?.type === 'Enum' && def.enum ? `Enum:${def.enum}` : def?.type ?? 'Untyped');

function readable(...maps) {
  const props = {};
  for (const map of maps) for (const [name, def] of Object.entries(map ?? {})) if (def.type !== 'Behavior' && def.type !== 'Formulas' && !/^On[A-Z]/.test(name)) props[name] ??= typeOf(def);
  return props;
}

// Position dans le fichier source de chaque ligne de la formule : texte de la valeur retrouvé ligne à ligne dans la source
function lineStarts(source, node, text) {
  const [from, to] = node.range;
  const raw = source.slice(from, to);
  const starts = [];
  let cursor = 0;
  for (const line of text.split('\n')) {
    const at = line.trim() ? raw.indexOf(line, cursor) : -1;
    starts.push(at < 0 ? null : from + at);
    if (at >= 0) cursor = at + line.length;
  }
  return starts;
}

// DataType des propriétés personnalisées → type du catalogue (Screen, Record, Table, média : non typés)
const COMPONENT_TYPES = { Text: 'Text', Number: 'Number', Currency: 'Number', Boolean: 'Boolean', DateAndTime: 'DateTime', Color: 'Color', Image: 'Image' };

// Propriétés de tout composant (instance et définition)
const COMPONENT_BASE = { X: 'Number', Y: 'Number', Width: 'Number', Height: 'Number', Visible: 'Boolean', Fill: 'Color' };

// Paramètres d'une propriété fonction : [{ name, type }] (Default ne rend pas le paramètre optionnel, vérifié par compile_canvas)
function parameters(prop) {
  const seq = prop.value?.get?.('Parameters', true);
  return (isSeq(seq) ? seq.items : []).flatMap((item) => pairs(item).map((p) => ({
    name: keyOf(p), type: COMPONENT_TYPES[p.value?.get?.('DataType')] ?? 'Untyped' })));
}

// Composants locaux (ComponentDefinitions) : propriétés lisibles, entrées des instances et de la définition, fonctions
// (Comp.Fn(x) typé, corps vérifié avec ses paramètres en portée). Où se trouve le corps et d'où la fonction s'appelle (relevé par compile_canvas) :
//   OutputFunction : corps dans la définition, appel depuis l'app et le composant
//   Action : corps (comportement) dans la définition, appel (comportement) depuis l'app
//   InputFunction : corps sur l'instance, appel depuis le composant
//   Event : corps (comportement) sur l'instance, appel (comportement) depuis le composant
function componentDefinitions(files) {
  const components = new Map();
  for (const file of files) {
    let doc;
    try { ({ doc } = parseYaml(file)); } catch { continue; }
    if (doc.errors.length || !isMap(doc.contents)) continue;
    for (const pair of pairs(doc.contents.get('ComponentDefinitions', true))) {
      const def = pair.value;
      if (!isMap(def) || def.get('DefinitionType') !== 'CanvasComponent') continue;
      const props = { ...COMPONENT_BASE };
      const instanceInputs = Object.fromEntries(Object.entries(COMPONENT_BASE).map(([k, type]) => [k, { type }]));
      const definitionInputs = { Width: { type: 'Number' }, Height: { type: 'Number' }, Fill: { type: 'Color' }, OnReset: { type: 'Behavior' } };
      const functions = {};
      for (const p of pairs(def.get('CustomProperties', true))) {
        const prop = keyOf(p);
        const kind = p.value?.get?.('PropertyKind');
        const type = COMPONENT_TYPES[p.value?.get?.('DataType')] ?? 'Untyped';
        const params = parameters(p);
        const returns = COMPONENT_TYPES[p.value?.get?.('ReturnType')] ?? 'Untyped';
        if (kind === 'Input') {
          props[prop] = type;
          instanceInputs[prop] = { type };
        } else if (kind === 'Output') {
          props[prop] = type;
          definitionInputs[prop] = { type };
        } else if (kind === 'OutputFunction') {
          functions[prop] = { returns: type, params, scope: 'all' };
          definitionInputs[prop] = { type, params };
        } else if (kind === 'Action') {
          functions[prop] = { returns, params, behavior: true, scope: 'instance' };
          definitionInputs[prop] = { type: 'Behavior', params };
        } else if (kind === 'InputFunction') {
          functions[prop] = { returns: type, params, scope: 'definition' };
          instanceInputs[prop] = { type, params };
        } else if (kind === 'Event') {
          functions[prop] = { returns, params, behavior: true, scope: 'definition' };
          instanceInputs[prop] = { type: 'Behavior', params };
        }
      }
      components.set(keyOf(pair), { props, instanceInputs, definitionInputs, functions });
    }
  }
  return components;
}

export class AppModel {
  // runtime : formules par défaut du catalogue (propriétés sans formule) et ordre des écrans, pour l'exécution
  constructor(appDir, { runtime = false } = {}) {
    this.appDir = appDir;
    this.runtime = runtime;
    this.catalog = loadCatalog();
    this.elements = [];
    this.rules = new Map(); // id → { file, owner, property, text, starts, lineCounter, node }
    this.enums = {};
  }

  static load(appDir, options) {
    const model = new AppModel(appDir, options);
    const files = walk(join(appDir, 'Src')).filter((f) => f.endsWith('.pa.yaml'));
    model.components = componentDefinitions(files);
    for (const file of files) model.addFile(file);
    model.addTests();
    model.collectEnums();
    model.dataSources = dataSources(appDir);
    model.powerFxV1 = powerFxV1(appDir);
    if (model.runtime) model.screens = screensOrder(files);
    return model;
  }

  addFile(file) {
    const { doc, lineCounter } = parseYaml(file);
    if (doc.errors.length) return;
    const ctx = { file, lineCounter, source: readFileSync(file, 'utf8') };
    const root = doc.contents;
    if (!isMap(root)) return;
    const { App, Screen } = this.catalog;

    const app = root.get('App', true);
    if (isMap(app)) {
      this.add(ctx, { name: 'App', kind: 'app', control: 'App', parent: null, screen: null, itemScope: null, items: null,
        props: { ...readable(App.inputs, App.outputs), ...APP_OUTPUTS } }, app.get('Properties', true), App.inputs);
    }
    for (const pair of pairs(root.get('Screens', true))) {
      const name = keyOf(pair);
      this.add(ctx, { name, kind: 'screen', control: 'Screen', parent: null, screen: name, itemScope: null, items: null,
        props: readable(Screen.inputs, Screen.outputs) }, pair.value?.get?.('Properties', true), Screen.inputs);
      this.children(ctx, pair.value?.get?.('Children', true), { name, screen: name, scope: null, control: null, variant: null });
    }
    // Définition d'un composant : vérifiée comme un écran ; ses propriétés personnalisées (Comp.Prop) sont celles de l'élément
    for (const pair of pairs(root.get('ComponentDefinitions', true))) {
      const name = keyOf(pair);
      const def = this.components.get(name);
      if (!def) continue;
      this.add(ctx, { name, kind: 'component', control: 'Component', parent: null, screen: name, itemScope: null, items: null,
        props: def.props, functions: def.functions }, pair.value?.get?.('Properties', true), def.definitionInputs);
      this.children(ctx, pair.value?.get?.('Children', true), { name, screen: name, scope: null, control: null, variant: null });
    }
  }

  // Tests Test Studio (tests/*.yaml, _app.yaml) : formules d'action d'un élément « test », sans symbole ni Self.
  // Étape : formule seule (scalaire) ou { Description, Formula } ; pas de '=' en tête
  addTests() {
    const dir = join(this.appDir, 'tests');
    if (!existsSync(dir)) return;
    const element = { name: 'Tests', kind: 'test', control: null, parent: null, screen: null, itemScope: null, items: null, props: {}, rules: [] };
    const formula = (ctx, owner, property, node) => {
      if (!isScalar(node) || typeof node.value !== 'string' || !node.value.trim()) return;
      const id = String(this.rules.size);
      this.rules.set(id, { file: ctx.file, owner, property, text: node.value, prefix: '', node, lineCounter: ctx.lineCounter,
        starts: lineStarts(ctx.source, node, node.value) });
      element.rules.push({ id, property, text: node.value, behavior: true, expected: null });
    };
    for (const name of readdirSync(dir).filter((f) => f.endsWith('.yaml')).sort()) {
      const file = join(dir, name);
      let parsed;
      try { parsed = parseYaml(file); } catch { continue; }
      const { doc, lineCounter } = parsed;
      if (doc.errors.length || !isMap(doc.contents)) continue;
      const ctx = { file, lineCounter, source: readFileSync(file, 'utf8') };
      if (name === '_app.yaml') {
        for (const pair of pairs(doc.contents)) formula(ctx, 'Tests', keyOf(pair), pair.value);
        continue;
      }
      const suite = doc.contents.get('Suite') ?? name;
      const cases = doc.contents.get('Cases', true);
      for (const c of isSeq(cases) ? cases.items : []) {
        if (!isMap(c)) continue;
        const steps = c.get('Steps', true);
        (isSeq(steps) ? steps.items : []).forEach((step, i) => {
          formula(ctx, `${suite} › ${c.get('Name')}`, `étape ${i + 1}`, isMap(step) ? step.get('Formula', true) : step);
        });
      }
    }
    this.elements.push(element);
  }

  children(ctx, seq, parent) {
    if (!isSeq(seq)) return;
    for (const item of seq.items) for (const pair of pairs(item)) this.control(ctx, keyOf(pair), pair.value, parent);
  }

  control(ctx, name, node, parent) {
    if (!isMap(node)) return;
    const typeName = String(node.get('Control') ?? '').replace(/@.*$/, '');
    const control = this.catalog.controls.get(typeName.toLowerCase());
    const variant = node.get('Variant');
    let props = {};
    let inputs = {};
    // Instance d'un composant local ou d'une bibliothèque du projet ; sinon : opaque
    const component = typeName === 'CanvasComponent' ? this.components.get(String(node.get('ComponentName') ?? '')) : null;
    if (component) {
      this.add(ctx, { name, kind: 'control', control: 'CanvasComponent', parent: parent.name, screen: parent.screen,
        itemScope: parent.scope, items: null, props: component.props, functions: component.functions }, node.get('Properties', true), component.instanceInputs);
      return;
    }
    if (control) {
      const inGroup = parent.control?.name === 'GroupContainer';
      const container = inGroup && parent.variant === 'AutoLayout' ? control.autoLayoutInputs
        : inGroup && parent.variant === 'GridLayout' ? control.gridLayoutInputs : {};
      inputs = { ...control.inputs, ...(variant && control.variantInputs?.[variant]), ...container };
      props = readable(inputs, control.outputs);
    }
    const replicates = control?.nesting?.replicates;
    const items = inputs.Items ? 'Items' : inputs.DataSource ? 'DataSource' : null;
    // Galerie : ThisItem pour ses propres formules (sauf Items) et ses descendants ; formulaire : pour ses cartes
    const ownScope = replicates && items === 'Items' ? name : parent.scope;
    const childScope = replicates ? name : parent.scope;
    this.add(ctx, { name, kind: 'control', control: control?.name ?? null, parent: parent.name, screen: parent.screen,
      itemScope: ownScope, items, props }, node.get('Properties', true), inputs, !control);
    this.children(ctx, node.get('Children', true), { name, screen: parent.screen, scope: childScope, control, variant });
  }

  add(ctx, element, properties, inputs, unknownControl = false) {
    element.rules = [];
    for (const pair of pairs(properties)) {
      const property = keyOf(pair);
      const node = pair.value;
      if (!isScalar(node) || typeof node.value !== 'string' || !node.value.startsWith('=')) continue;
      const def = inputs?.[property];
      // Propriété hors catalogue : formule sans type attendu.
      // Propriétés d'action : Behavior pour App et Screen ; le catalogue des contrôles type les On… en Boolean
      const behavior = def?.type === 'Behavior' || /^On[A-Z]/.test(property);
      const text = node.value.slice(1);
      const id = String(this.rules.size);
      this.rules.set(id, { file: ctx.file, owner: element.name, property, text, node, lineCounter: ctx.lineCounter,
        starts: lineStarts(ctx.source, node, node.value) });
      // Corps d'une fonction de composant : ses paramètres en portée
      const params = def?.params && Object.fromEntries(def.params.map((p) => [p.name, p.type]));
      element.rules.push({ id, property, text, behavior, expected: unknownControl || behavior || !def ? null : typeOf(def), params });
    }
    if (this.runtime) {
      const set = new Set(element.rules.map((r) => r.property));
      const defaults = Object.entries(inputs ?? {}).filter(([name, def]) => typeof def?.default === 'string' && !set.has(name));
      if (defaults.length) element.defaults = Object.fromEntries(defaults.map(([name, def]) => [name, def.default]));
    }
    this.elements.push(element);
  }

  collectEnums() {
    const add = (def) => {
      if (def?.type !== 'Enum' || !def.enum || !def.values) return;
      const set = (this.enums[def.enum] ??= new Set());
      for (const v of def.values) set.add(v);
    };
    const { controls, App, Screen } = this.catalog;
    for (const c of [...controls.values(), App, Screen]) {
      for (const group of [c.inputs, c.outputs, c.autoLayoutInputs, c.gridLayoutInputs, ...Object.values(c.variantInputs ?? {})]) {
        for (const def of Object.values(group ?? {})) add(def);
      }
    }
  }

  toJSON() {
    const enums = Object.fromEntries(Object.entries(this.enums).map(([k, v]) => [k, [...v]]));
    return { elements: this.elements, enums, dataSources: this.dataSources.sources, optionSets: this.dataSources.optionSets,
      booleanOptionSets: this.dataSources.booleanOptionSets, powerFxV1: this.powerFxV1, screens: this.screens };
  }

  // Position (ligne, colonne) dans le fichier d'un décalage dans le texte de la formule
  position(id, offset) {
    const rule = this.rules.get(id);
    const prefix = rule.prefix ?? '=';
    const value = prefix + rule.text;
    const index = Math.min(offset + prefix.length, value.length);
    const before = value.slice(0, index).split('\n');
    const lineIndex = before.length - 1;
    const start = rule.starts[lineIndex];
    const at = start === null || start === undefined ? rule.node.range[0] : start + before[lineIndex].length;
    const { line, col } = rule.lineCounter.linePos(at);
    return { file: rule.file, line, col };
  }
}

// Ordre des écrans de Studio (_EditorState.pa.yaml → ScreensOrder)
function screensOrder(files) {
  const file = files.find((f) => f.endsWith('_EditorState.pa.yaml'));
  if (!file) return undefined;
  const order = parseYaml(file).doc.toJS()?.EditorState?.ScreensOrder;
  return Array.isArray(order) ? order.map(String) : undefined;
}

// ---- Sources de données (app.msapr → References/DataSources.json) ----

const label = (l) => l?.UserLocalizedLabel?.Label ?? l?.LocalizedLabels?.[0]?.Label ?? null;

function parseJson(text) {
  try {
    return typeof text === 'string' ? JSON.parse(text) : text;
  } catch {
    return undefined;
  }
}

const stripBom = (text) => (text?.charCodeAt(0) === 0xfeff ? text.slice(1) : text);

function columnType(a) {
  const typeName = a.AttributeTypeName?.Value ?? '';
  switch (a.AttributeType) {
    case 'String': case 'Memo': case 'EntityName': return 'Text';
    case 'Integer': case 'BigInt': case 'Decimal': case 'Double': case 'Money': return 'Number';
    case 'Boolean': return 'Boolean';
    case 'DateTime': return a.Format === 'DateOnly' ? 'Date' : 'DateTime';
    case 'Uniqueidentifier': return 'Guid';
    case 'Lookup': case 'Customer': case 'Owner': return 'Lookup';
    case 'Picklist': case 'State': case 'Status': return 'Choice';
    default:
      if (typeName === 'MultiSelectPicklistType') return 'Choices';
      if (typeName === 'ImageType') return 'Image';
      if (typeName === 'FileType') return 'File';
      return 'Untyped';
  }
}

// Choix de l'app : entrées OptionSetInfo (nom dans les formules, valeurs, choix Oui/Non), indexées par « Table|colonne »
function optionSetInfos(dataSources) {
  const byColumn = new Map();
  const sets = {};
  for (const s of dataSources) {
    if (s?.Type !== 'OptionSetInfo' || !s.DisplayName) continue;
    sets[s.DisplayName] = { values: Object.values(s.OptionSetInfoNameMapping ?? {}), boolean: !!s.OptionSetIsBooleanValued };
    const refs = Object.values(s.OptionSetReference ?? {});
    if (!refs.length) refs.push({ OptionSetReferenceEntityName: s.RelatedEntityName, OptionSetReferenceColumnName: s.RelatedColumnInvariantName });
    for (const r of refs) byColumn.set(`${r.OptionSetReferenceEntityName}|${r.OptionSetReferenceColumnName}`, s.DisplayName);
  }
  return { byColumn, sets };
}

// Version du langage de l'app : Power Fx 1.0 si l'indicateur powerfxv1 est activé, sinon mode compatibilité (défaut de Studio)
function powerFxV1(appDir) {
  const msapr = readdirSync(appDir).find((f) => f.endsWith('.msapr'));
  try {
    return msapr ? parseJson(stripBom(readZipEntry(join(appDir, msapr), 'msapp/Properties.json')?.toString('utf8')))?.AppPreviewFlagsMap?.powerfxv1 === true : false;
  } catch {
    return false;
  }
}

// Sources de données de l'app (app.msapr → References/DataSources.json, au format écrit par Studio)
export function dataSources(appDir) {
  const result = { sources: [], optionSets: {}, booleanOptionSets: [] };
  const msapr = readdirSync(appDir).find((f) => f.endsWith('.msapr'));
  if (!msapr) return result;
  const read = (path) => parseJson(stripBom(readZipEntry(join(appDir, msapr), path)?.toString('utf8')));
  // Thèmes modernes (App.Theme = PowerAppsTheme) : noms connus, non typés
  for (const t of read('References/ModernThemes.json')?.Themes ?? []) {
    if (t?.EntityName) result.sources.push({ name: t.EntityName, kind: 'opaque' });
  }
  const DataSources = read('References/DataSources.json')?.DataSources ?? [];
  const choices = optionSetInfos(DataSources);
  for (const [name, set] of Object.entries(choices.sets)) {
    result.optionSets[name] = set.values;
    if (set.boolean) result.booleanOptionSets.push(name);
  }

  for (const s of DataSources) {
    if (!s?.Name || s.Type === 'OptionSetInfo' || s.Type === 'ViewInfo') continue;
    const definition = s.Type === 'NativeCDSDataSourceInfo' ? parseJson(s.TableDefinition) : undefined;
    const meta = parseJson(definition?.EntityMetadata);
    if (!meta?.Attributes) {
      // Connecteur, Excel, table sans métadonnées : nom connu, non typé
      if (!result.sources.some((x) => x.name === s.Name)) result.sources.push({ name: s.Name, kind: 'opaque' });
      continue;
    }
    // Noms d'affichage de Studio (doublons déjà levés : « Notes (pptst_notes) ») ; à défaut, ceux des métadonnées
    const names = s.NativeCDSDataSourceInfoNameMapping ?? {};
    const displayOf = (logical, fallback) => names[logical] ?? fallback;
    const columns = [];
    for (const a of meta.Attributes) {
      const type = columnType(a);
      // Colonnes techniques (xxxname, identifiant d'une image…) : absentes des formules, sauf l'image elle-même
      if (a.IsValidForRead === false || (a.AttributeOf && type !== 'Image')) continue;
      const column = { name: a.LogicalName, display: displayOf(a.LogicalName, label(a.DisplayName)), type };
      if (type === 'Lookup') {
        column.targets = a.Targets ?? [];
        // Dans les formules, un lookup porte le nom de sa propriété de navigation (pptst_Projet)
        const nav = meta.ManyToOneRelationships?.find((r) => r.ReferencingAttribute === a.LogicalName)?.ReferencingEntityNavigationPropertyName;
        if (nav && names[nav]) column.name = nav;
        column.display = displayOf(column.name, column.display);
      }
      if (type === 'Choice' || type === 'Choices' || type === 'Boolean') {
        const set = choices.byColumn.get(`${s.Name}|${a.LogicalName}`);
        if (set) {
          column.type = type === 'Choices' ? 'Choices' : 'Choice';
          column.optionSet = set;
        } else if (type !== 'Boolean') {
          column.type = 'Untyped';
        }
      }
      columns.push(column);
    }
    // Relations 1-N : table des lignes liées (Projet.'Tâches pp')
    for (const r of meta.OneToManyRelationships ?? []) {
      const nav = r.ReferencedEntityNavigationPropertyName;
      if (nav && names[nav]) columns.push({ name: nav, display: names[nav], type: 'Relation', targets: [r.ReferencingEntity] });
    }
    result.sources.push({ name: s.Name, kind: 'cds', logicalName: s.LogicalName ?? meta.LogicalName, columns });
  }
  return result;
}


// @vitest-environment jsdom
import { describe, expect, it } from 'vitest';
import { sanitizeHtml } from './html';

// Contenu relevé au player (relevé du player « Classiques restants », HtmlViewer)
describe('sanitizeHtml', () => {
  const html = `<p>par <b>gras</b> <a href='https://example.com'>lien</a></p><script>x=1</script><div style='color:red;font-size:30px'>rouge</div><img src='https://example.com/a.png' width='40'>`;

  it('retire le script, garde style en ligne, image et lien', () => {
    const out = sanitizeHtml(html);
    expect(out).not.toContain('script');
    expect(out).toContain('style="color:red;font-size:30px"');
    expect(out).toContain('<img src="https://example.com/a.png" width="40">');
    expect(out).toContain('<a href="https://example.com">lien</a>');
  });

  it('retire gestionnaires d\'évènement, javascript: et <style>', () => {
    const out = sanitizeHtml(`<img src=x onerror="alert(1)"><a href="javascript:alert(1)">x</a><style>body{display:none}</style>`);
    expect(out).not.toMatch(/onerror|javascript:|<style/);
  });

  it('retire iframe, svg, form et link, garde input du formulaire', () => {
    const out = sanitizeHtml(`<iframe src="x"></iframe><svg></svg><link rel="a"><form><input value="a"></form><button>b</button>`);
    expect(out).not.toMatch(/iframe|svg|<link|<form/);
    expect(out).toContain('<input');
    expect(out).toContain('<button>');
  });
});

import { describe, expect, it } from 'vitest';
import { createApi, HostError, HostUnreachable } from './api';

// Une réponse HTTP réduite à ce que api.ts en lit
const response = (status: number, body?: unknown, text?: string): Response =>
  ({
    ok: status >= 200 && status < 300,
    status,
    statusText: `statut ${status}`,
    text: async () => (body === undefined ? (text ?? '') : JSON.stringify(body)),
  }) as unknown as Response;

const apiOf = (impl: (url: string, init?: RequestInit) => Promise<Response>) =>
  createApi(impl as unknown as typeof fetch);

describe('api', () => {
  it('ouvre un chemin et lit l app', async () => {
    const calls: [string, RequestInit | undefined][] = [];
    const api = apiOf(async (url, init) => {
      calls.push([url, init]);
      return response(200, { id: 'a1', name: 'MonApp', path: 'C:/Dev/MonApp', loaded: '2026-11-09T00:00:00Z' });
    });
    const app = await api.open('C:/Dev/MonApp');
    const [url, init] = calls[0]!;
    expect(app.id).toBe('a1');
    expect(url).toBe('/app');
    expect(init?.method).toBe('POST');
    expect(JSON.parse(String(init?.body))).toEqual({ path: 'C:/Dev/MonApp' });
  });

  // .msapp déposé : octets bruts au corps, nom encodé dans X-File-Name (le moteur ne reçoit aucun chemin)
  it('poste les octets d un depot', async () => {
    const seen: { url: string; init?: RequestInit }[] = [];
    const api = apiOf(async (url, init) => {
      seen.push({ url, init });
      return response(200, { id: 'u1', name: 'Deposee', path: '/tmp/x/Deposee.msapp', loaded: '' });
    });
    const file = new File(['..'], 'Déposee.msapp');
    const app = await api.upload(file);
    expect(app.id).toBe('u1');
    expect(seen[0]!.url).toBe('/app/upload');
    expect(seen[0]!.init?.method).toBe('POST');
    expect((seen[0]!.init?.headers as Record<string, string>)['X-File-Name']).toBe(encodeURIComponent('Déposee.msapp'));
    expect(seen[0]!.init?.body).toBe(file);
  });

  // L'id tient sa place dans l'URL, encodé : c'est lui qui sépare les apps sur /ws et /media
  it('les URL portent l id et le chemin', async () => {
    const urls: string[] = [];
    const api = apiOf(async (url, init) => {
      urls.push(`${init?.method ?? 'GET'} ${url}`);
      return response(200);
    });
    await api.apps();
    await api.reload('a/b');
    await api.close('a1');
    await api.browse('C:\\Dev');
    await api.browse(null);
    expect(urls).toEqual(['GET /app', 'POST /app/a%2Fb/reload', 'DELETE /app/a1', 'GET /fs?path=C%3A%5CDev', 'GET /fs']);
  });

  it('le refus du moteur arrive avec son message', async () => {
    const api = apiOf(async () => response(400, { error: 'C:\\x : dossier Src absent, ce n est pas une canvas app' }));
    await expect(api.open('C:\\x')).rejects.toThrow('dossier Src absent');
  });

  it('une réponse qui n est pas du JSON dit le statut', async () => {
    const api = apiOf(async () => response(500, undefined, '<html>'));
    await expect(api.apps()).rejects.toThrow('500 statut 500');
  });

  it('un moteur muet est une erreur de l hôte', async () => {
    const api = apiOf(async () => {
      throw new TypeError('fetch failed');
    });
    await expect(api.apps()).rejects.toBeInstanceOf(HostUnreachable);
    // la message brute du navigateur, sans habillage
    await expect(api.apps()).rejects.toThrow('fetch failed');
  });
});

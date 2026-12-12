export interface HealthResponse {
  status: string;
  database: string;
  checkedAtUtc: string;
}

export async function fetchHealth(signal?: AbortSignal): Promise<HealthResponse> {
  const response = await fetch('/api/v1/health', {
    method: 'GET',
    headers: { Accept: 'application/json' },
    signal,
  });

  if (!response.ok) {
    throw new Error('Sistem bağlantısı kurulamadı.');
  }

  return (await response.json()) as HealthResponse;
}

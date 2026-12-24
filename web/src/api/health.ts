export async function isHealthy(signal: AbortSignal): Promise<boolean> {
  const response = await fetch('/health', { signal })
  return response.ok
}

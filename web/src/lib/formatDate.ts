// Formateo explícito en español y en la zona horaria del navegador.
// Nunca usar toLocaleString() sin argumentos.

const weekdayFormatter = new Intl.DateTimeFormat('es', { weekday: 'short' });
const dayMonthFormatter = new Intl.DateTimeFormat('es', {
  day: 'numeric',
  month: 'short',
});
const timeFormatter = new Intl.DateTimeFormat('es', {
  hour: '2-digit',
  minute: '2-digit',
  hour12: false,
});

function capitalizeFirst(value: string): string {
  const cleaned = value.replace(/\.$/, '').trim();
  if (cleaned.length === 0) {
    return cleaned;
  }
  return cleaned[0].toUpperCase() + cleaned.slice(1);
}

/**
 * Formatea una fecha ISO UTC en la zona horaria del navegador, por ejemplo:
 * "Sáb 25 oct · 19:00".
 */
export function formatMatchKickoff(isoUtc: string): string {
  const date = new Date(isoUtc);
  if (Number.isNaN(date.getTime())) {
    return '';
  }

  const weekday = capitalizeFirst(weekdayFormatter.format(date));
  const dayMonth = dayMonthFormatter.format(date).replace(/\.$/, '');
  const time = timeFormatter.format(date);

  return `${weekday} ${dayMonth} · ${time}`;
}

/**
 * Convierte un instante ISO UTC al formato requerido por <input type="datetime-local">
 * en la zona horaria local del navegador (YYYY-MM-DDTHH:mm).
 */
export function toDateTimeLocalValue(isoUtc: string): string {
  const date = new Date(isoUtc);
  if (Number.isNaN(date.getTime())) {
    return '';
  }

  const pad = (n: number) => String(n).padStart(2, '0');
  const year = date.getFullYear();
  const month = pad(date.getMonth() + 1);
  const day = pad(date.getDate());
  const hours = pad(date.getHours());
  const minutes = pad(date.getMinutes());

  return `${year}-${month}-${day}T${hours}:${minutes}`;
}

/**
 * Convierte un valor de <input type="datetime-local"> (en hora local del navegador)
 * a una cadena ISO 8601 en UTC para enviar al servidor.
 */
export function fromDateTimeLocalToUtcIso(localValue: string): string | null {
  if (!localValue) {
    return null;
  }
  const parsed = new Date(localValue);
  if (Number.isNaN(parsed.getTime())) {
    return null;
  }
  return parsed.toISOString();
}

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5155';

export class ApiError extends Error {
  constructor(message, status, problemDetails = null) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.problemDetails = problemDetails;
  }
}

async function request(path, options = {}) {
  const response = await fetch(`${API_BASE_URL}${path}`, {
    headers: {
      'Content-Type': 'application/json',
      ...options.headers,
    },
    ...options,
  });

  const text = await response.text();
  const data = text ? JSON.parse(text) : null;

  if (!response.ok) {
    let message = data?.detail || data?.title || `Request failed with status ${response.status}`;
    if (data?.errors) {
      const fieldMessages = Object.entries(data.errors)
        .flatMap(([field, msgs]) => msgs.map((m) => (field ? `${field}: ${m}` : m)));
      if (fieldMessages.length > 0) {
        message = fieldMessages.join(' | ');
      }
    }
    throw new ApiError(message, response.status, data);
  }

  return data;
}

export function getSlots({ propertyId, from, to, page = 1, pageSize = 20 } = {}) {
  const params = new URLSearchParams();
  if (propertyId) params.set('propertyId', propertyId);
  if (from) params.set('from', new Date(from).toISOString());
  if (to) params.set('to', new Date(to).toISOString());
  params.set('page', String(page));
  params.set('pageSize', String(pageSize));

  return request(`/slots?${params.toString()}`);
}

export function createSlot(payload) {
  return request('/slots', {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function createBooking(slotId, payload) {
  return request(`/slots/${slotId}/bookings`, {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function transitionBooking(bookingId, payload) {
  return request(`/bookings/${bookingId}/transitions`, {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function getBookingHistory(bookingId) {
  return request(`/bookings/${bookingId}/history`);
}

export { API_BASE_URL };

import { useCallback, useEffect, useState } from 'react';
import {
  API_BASE_URL,
  createBooking,
  createSlot,
  getBookingHistory,
  getSlots,
  transitionBooking,
} from './api/bookingApi';
import './App.css';

function toLocalDateTimeInput(date) {
  const pad = (n) => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

function formatDateTime(iso) {
  if (!iso) return '—';
  return new Date(iso).toLocaleString();
}

export default function App() {
  const [banner, setBanner] = useState(null);

  // Slots state
  const [slotsData, setSlotsData] = useState({ items: [], page: 1, pageSize: 10, totalCount: 0, totalPages: 0 });
  const [loadingSlots, setLoadingSlots] = useState(false);
  const [filters, setFilters] = useState({ propertyId: '', from: '', to: '', page: 1, pageSize: 10 });

  // Create slot form
  const tomorrow = new Date(Date.now() + 24 * 60 * 60 * 1000);
  const [slotForm, setSlotForm] = useState({
    propertyId: '3fa85f64-5717-4562-b3fc-2c963f66afa6',
    startsAt: toLocalDateTimeInput(tomorrow),
    durationMinutes: 45,
    capacity: 5,
  });

  // Booking form
  const [selectedSlot, setSelectedSlot] = useState(null);
  const [bookingForm, setBookingForm] = useState({
    renterEmail: 'alex.morgan@example.com',
    partySize: 2,
  });

  // Tracked bookings & active booking inspection
  const [bookings, setBookings] = useState(() => {
    try {
      const saved = localStorage.getItem('property_booking_recent');
      return saved ? JSON.parse(saved) : [];
    } catch {
      return [];
    }
  });
  const [bookingIdInput, setBookingIdInput] = useState('');
  const [transitionForm, setTransitionForm] = useState({
    targetStatus: 'Cancelled',
    actor: 'Renter',
    reason: 'Schedule conflict',
  });
  const [history, setHistory] = useState([]);
  const [loadingHistory, setLoadingHistory] = useState(false);

  useEffect(() => {
    try {
      localStorage.setItem('property_booking_recent', JSON.stringify(bookings));
    } catch {
      // ignore storage errors
    }
  }, [bookings]);

  const showSuccess = (message) => setBanner({ type: 'success', message });
  const showError = (err) => setBanner({ type: 'error', message: err.message || 'An error occurred.' });

  const loadSlots = useCallback(async (overrideFilters = null) => {
    const active = overrideFilters || filters;
    setLoadingSlots(true);
    try {
      const data = await getSlots(active);
      setSlotsData(data);
      setSelectedSlot((prev) => (prev ? data.items.find((s) => s.id === prev.id) ?? prev : null));
    } catch (err) {
      showError(err);
    } finally {
      setLoadingSlots(false);
    }
  }, [filters]);

  useEffect(() => {
    loadSlots();
  }, [loadSlots]);

  const handleCreateSlot = async (e) => {
    e.preventDefault();
    setBanner(null);
    try {
      const created = await createSlot({
        propertyId: slotForm.propertyId.trim(),
        startsAt: new Date(slotForm.startsAt).toISOString(),
        durationMinutes: Number(slotForm.durationMinutes),
        capacity: Number(slotForm.capacity),
      });
      showSuccess(`Created slot ${created.id} (capacity: ${created.capacity})`);
      setSelectedSlot(created);
      await loadSlots({ ...filters, page: 1 });
    } catch (err) {
      showError(err);
    }
  };

  const handleCreateBooking = async (e) => {
    e.preventDefault();
    if (!selectedSlot) return;
    setBanner(null);
    try {
      const created = await createBooking(selectedSlot.id, {
        renterEmail: bookingForm.renterEmail.trim(),
        partySize: Number(bookingForm.partySize),
      });
      setBookings((prev) => [created, ...prev.filter((b) => b.id !== created.id)].slice(0, 20));
      setBookingIdInput(created.id);
      showSuccess(`Booking ${created.id} confirmed for ${created.renterEmail} (${created.partySize} seats)`);
      await loadSlots();
      await fetchHistory(created.id);
    } catch (err) {
      showError(err);
    }
  };

  const fetchHistory = async (targetId) => {
    const id = (targetId ?? bookingIdInput).trim();
    if (!id) return;
    setLoadingHistory(true);
    try {
      const entries = await getBookingHistory(id);
      setHistory(entries);
    } catch (err) {
      setHistory([]);
      showError(err);
    } finally {
      setLoadingHistory(false);
    }
  };

  const handleTransition = async (e) => {
    e.preventDefault();
    const id = bookingIdInput.trim();
    if (!id) return;
    setBanner(null);
    try {
      const updated = await transitionBooking(id, {
        targetStatus: transitionForm.targetStatus,
        actor: transitionForm.actor,
        reason: transitionForm.reason || null,
      });
      setBookings((prev) => prev.map((b) => (b.id === updated.id ? updated : b)));
      showSuccess(`Booking ${updated.id} transitioned to ${updated.status}`);
      await loadSlots();
      await fetchHistory(updated.id);
    } catch (err) {
      showError(err);
    }
  };

  const handleFilterSubmit = (e) => {
    e.preventDefault();
    const next = { ...filters, page: 1 };
    setFilters(next);
    loadSlots(next);
  };

  const handlePageChange = (newPage) => {
    const next = { ...filters, page: newPage };
    setFilters(next);
    loadSlots(next);
  };

  return (
    <div className="app-shell">
      <header className="app-header">
        <div>
          <h1>Property Showing Booking Manager</h1>
          <p className="subtitle">Connected to API: <code>{API_BASE_URL}</code></p>
        </div>
        <a className="swagger-link" href={`${API_BASE_URL}/swagger`} target="_blank" rel="noreferrer">
          Open Swagger UI
        </a>
      </header>

      {banner && (
        <div className={`banner banner-${banner.type}`} role="alert">
          <span>{banner.message}</span>
          <button type="button" className="banner-close" onClick={() => setBanner(null)}>×</button>
        </div>
      )}

      <main className="grid-layout">
        {/* 1. Create Slot */}
        <section className="card">
          <h2>1. Create Showing Slot <span className="endpoint-tag">POST /slots</span></h2>
          <form onSubmit={handleCreateSlot} className="form-stack">
            <label>
              Property ID (GUID)
              <div className="input-row">
                <input
                  type="text"
                  value={slotForm.propertyId}
                  onChange={(e) => setSlotForm({ ...slotForm, propertyId: e.target.value })}
                  required
                />
                <button
                  type="button"
                  className="btn-secondary"
                  onClick={() => setSlotForm({ ...slotForm, propertyId: crypto.randomUUID() })}
                >
                  New GUID
                </button>
              </div>
            </label>

            <label>
              Starts At (Local Time)
              <input
                type="datetime-local"
                value={slotForm.startsAt}
                onChange={(e) => setSlotForm({ ...slotForm, startsAt: e.target.value })}
                required
              />
            </label>

            <div className="two-col">
              <label>
                Duration (15–120 min)
                <input
                  type="number"
                  min={15}
                  max={120}
                  value={slotForm.durationMinutes}
                  onChange={(e) => setSlotForm({ ...slotForm, durationMinutes: e.target.value })}
                  required
                />
              </label>

              <label>
                Capacity (1–20 seats)
                <input
                  type="number"
                  min={1}
                  max={20}
                  value={slotForm.capacity}
                  onChange={(e) => setSlotForm({ ...slotForm, capacity: e.target.value })}
                  required
                />
              </label>
            </div>

            <button type="submit" className="btn-primary">Create Showing Slot</button>
          </form>
        </section>

        {/* 2. Create Booking */}
        <section className="card">
          <h2>2. Book Showing Slot <span className="endpoint-tag">POST /slots/{'{id}'}/bookings</span></h2>
          {selectedSlot ? (
            <form onSubmit={handleCreateBooking} className="form-stack">
              <div className="selected-slot-box">
                <div><strong>Slot:</strong> <code>{selectedSlot.id}</code></div>
                <div><strong>Starts:</strong> {formatDateTime(selectedSlot.startsAt)}</div>
                <div><strong>Remaining Seats:</strong> {selectedSlot.remainingSeats} / {selectedSlot.capacity}</div>
              </div>

              <label>
                Renter Email
                <input
                  type="email"
                  value={bookingForm.renterEmail}
                  onChange={(e) => setBookingForm({ ...bookingForm, renterEmail: e.target.value })}
                  required
                />
              </label>

              <label>
                Party Size (1–6)
                <input
                  type="number"
                  min={1}
                  max={6}
                  value={bookingForm.partySize}
                  onChange={(e) => setBookingForm({ ...bookingForm, partySize: e.target.value })}
                  required
                />
              </label>

              <button type="submit" className="btn-primary">Confirm Booking</button>
            </form>
          ) : (
            <p className="empty-hint">Select a showing slot from the list below to book seats.</p>
          )}
        </section>

        {/* 3. Slots List */}
        <section className="card card-wide">
          <div className="card-header-row">
            <h2>3. Showing Slots <span className="endpoint-tag">GET /slots</span></h2>
            <button type="button" className="btn-secondary" onClick={() => loadSlots()} disabled={loadingSlots}>
              {loadingSlots ? 'Refreshing...' : 'Refresh'}
            </button>
          </div>

          <form onSubmit={handleFilterSubmit} className="filter-bar">
            <input
              type="text"
              placeholder="Filter by Property ID (GUID)"
              value={filters.propertyId}
              onChange={(e) => setFilters({ ...filters, propertyId: e.target.value })}
            />
            <input
              type="datetime-local"
              title="From"
              value={filters.from}
              onChange={(e) => setFilters({ ...filters, from: e.target.value })}
            />
            <input
              type="datetime-local"
              title="To"
              value={filters.to}
              onChange={(e) => setFilters({ ...filters, to: e.target.value })}
            />
            <input
              type="number"
              min={1}
              max={100}
              style={{ width: '90px' }}
              title="Page Size (max 100)"
              value={filters.pageSize}
              onChange={(e) => setFilters({ ...filters, pageSize: Number(e.target.value) })}
            />
            <button type="submit" className="btn-secondary">Apply Filters</button>
          </form>

          {slotsData.items.length === 0 ? (
            <p className="empty-hint">No showing slots found.</p>
          ) : (
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Starts At</th>
                    <th>Duration</th>
                    <th>Seats (Remaining / Total)</th>
                    <th>Property ID</th>
                    <th>Action</th>
                  </tr>
                </thead>
                <tbody>
                  {slotsData.items.map((slot) => (
                    <tr key={slot.id} className={selectedSlot?.id === slot.id ? 'row-selected' : ''}>
                      <td>{formatDateTime(slot.startsAt)}</td>
                      <td>{slot.durationMinutes} min</td>
                      <td>
                        <span className={`badge ${slot.remainingSeats > 0 ? 'badge-green' : 'badge-red'}`}>
                          {slot.remainingSeats} / {slot.capacity}
                        </span>
                      </td>
                      <td><code className="short-id">{slot.propertyId}</code></td>
                      <td>
                        <button
                          type="button"
                          className="btn-primary btn-sm"
                          onClick={() => setSelectedSlot(slot)}
                        >
                          Select to Book
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}

          <div className="pagination">
            <span>Page {slotsData.page} of {Math.max(1, slotsData.totalPages)} ({slotsData.totalCount} total)</span>
            <div className="input-row">
              <button
                type="button"
                className="btn-secondary btn-sm"
                disabled={slotsData.page <= 1}
                onClick={() => handlePageChange(slotsData.page - 1)}
              >
                Previous
              </button>
              <button
                type="button"
                className="btn-secondary btn-sm"
                disabled={slotsData.page >= slotsData.totalPages}
                onClick={() => handlePageChange(slotsData.page + 1)}
              >
                Next
              </button>
            </div>
          </div>
        </section>

        {/* 4. Booking Transitions & History */}
        <section className="card card-wide">
          <h2>
            4. Booking Transitions & Audit History{' '}
            <span className="endpoint-tag">POST /bookings/{'{id}'}/transitions</span>{' '}
            <span className="endpoint-tag">GET /bookings/{'{id}'}/history</span>
          </h2>

          <div className="two-col-wide">
            <div className="form-stack">
              <label>
                Booking ID (select recent or paste GUID)
                <div className="input-row">
                  <input
                    type="text"
                    placeholder="Booking GUID"
                    value={bookingIdInput}
                    onChange={(e) => setBookingIdInput(e.target.value)}
                  />
                  <button
                    type="button"
                    className="btn-secondary"
                    onClick={() => fetchHistory()}
                    disabled={!bookingIdInput.trim() || loadingHistory}
                  >
                    {loadingHistory ? 'Loading...' : 'Load History'}
                  </button>
                </div>
              </label>

              {bookings.length > 0 && (
                <div className="recent-bookings">
                  <span className="small-label">Recent Bookings:</span>
                  <div className="chip-list">
                    {bookings.map((b) => (
                      <button
                        key={b.id}
                        type="button"
                        className={`chip ${bookingIdInput === b.id ? 'chip-active' : ''}`}
                        onClick={() => {
                          setBookingIdInput(b.id);
                          fetchHistory(b.id);
                        }}
                      >
                        {b.renterEmail} ({b.status})
                      </button>
                    ))}
                  </div>
                </div>
              )}

              <form onSubmit={handleTransition} className="form-stack">
                <div className="two-col">
                  <label>
                    Target Status
                    <select
                      value={transitionForm.targetStatus}
                      onChange={(e) => setTransitionForm({ ...transitionForm, targetStatus: e.target.value })}
                    >
                      <option value="Cancelled">Cancelled</option>
                      <option value="Attended">Attended</option>
                      <option value="NoShow">NoShow</option>
                    </select>
                  </label>

                  <label>
                    Actor
                    <select
                      value={transitionForm.actor}
                      onChange={(e) => setTransitionForm({ ...transitionForm, actor: e.target.value })}
                    >
                      <option value="Renter">Renter</option>
                      <option value="Owner">Owner</option>
                    </select>
                  </label>
                </div>

                <label>
                  Reason (optional)
                  <input
                    type="text"
                    value={transitionForm.reason}
                    onChange={(e) => setTransitionForm({ ...transitionForm, reason: e.target.value })}
                    maxLength={500}
                  />
                </label>

                <button type="submit" className="btn-primary" disabled={!bookingIdInput.trim()}>
                  Apply Status Transition
                </button>
              </form>
            </div>

            <div>
              <h3>Booking History</h3>
              {history.length === 0 ? (
                <p className="empty-hint">Load a booking ID to inspect its status transition history.</p>
              ) : (
                <ul className="history-list">
                  {history.map((entry) => (
                    <li key={entry.id} className="history-item">
                      <div className="history-top">
                        <strong>
                          {entry.previousStatus ? `${entry.previousStatus} → ${entry.newStatus}` : `Created (${entry.newStatus})`}
                        </strong>
                        <span className="badge badge-neutral">{entry.actor}</span>
                      </div>
                      {entry.reason && <div className="history-reason">{entry.reason}</div>}
                      <div className="history-time">{formatDateTime(entry.changedAt)}</div>
                    </li>
                  ))}
                </ul>
              )}
            </div>
          </div>
        </section>
      </main>
    </div>
  );
}

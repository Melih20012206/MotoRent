import { useEffect, useState } from "react";
import { createRoot } from "react-dom/client";

type AvailabilityDay = {
    date: string;
    isBooked: boolean;
};

type CalendarProps = {
    days: AvailabilityDay[];
    dailyPrice: number;
    bookingUrl?: string;
};

const dateFormat = new Intl.DateTimeFormat("bg-BG", {
    day: "2-digit",
    month: "2-digit",
    timeZone: "UTC"
});

const priceFormat = new Intl.NumberFormat("bg-BG", {
    style: "currency",
    currency: "EUR"
});

function formatDay(date: string) {
    return dateFormat.format(new Date(`${date}T00:00:00Z`));
}

function RentalCalendar({ days, dailyPrice, bookingUrl }: CalendarProps) {
    const [start, setStart] = useState<number | null>(null);
    const [end, setEnd] = useState<number | null>(null);
    const [error, setError] = useState("");

    useEffect(() => {
        const fallback = document.getElementById("rental-calendar-fallback");

        if (fallback) {
            fallback.hidden = true;
        }
    }, []);

    function selectDay(index: number) {
        setError("");

        if (start === null || end !== null) {
            setStart(index);
            setEnd(null);
            return;
        }

        const first = Math.min(start, index);
        const last = Math.max(start, index);

        if (days.slice(first, last + 1).some(day => day.isBooked)) {
            setError("В избрания период има заети дни. Избери друга крайна дата.");
            return;
        }

        setStart(first);
        setEnd(last);
    }

    const numberOfDays = start !== null && end !== null ? end - start + 1 : 0;
    let requestUrl: URL | null = null;

    if (bookingUrl && start !== null && end !== null) {
        requestUrl = new URL(bookingUrl, window.location.origin);
        requestUrl.searchParams.set("startDate", days[start].date);
        requestUrl.searchParams.set("endDate", days[end].date);
    }

    return (
        <section className="moto-calendar" aria-labelledby="rental-calendar-title">
            <h2 id="rental-calendar-title">Наличност за следващите 30 дни</h2>

            {bookingUrl && (
                <p>
                    Избери начална и крайна дата. За еднодневен наем натисни
                    същата дата два пъти.
                </p>
            )}

            <ul className="moto-calendar-grid">
                {days.map((day, index) => {
                    const selected = start !== null &&
                        index >= start && index <= (end ?? start);

                    const statusClass = day.isBooked
                        ? "moto-calendar-day-booked"
                        : "moto-calendar-day-available";
                    const dayClass = `moto-calendar-day ${statusClass}`;

                    return (
                        <li key={day.date}>
                            {bookingUrl ? (
                                <button
                                    type="button"
                                    className={dayClass}
                                    disabled={day.isBooked}
                                    aria-pressed={selected}
                                    onClick={() => selectDay(index)}
                                >
                                    <time dateTime={day.date}>{formatDay(day.date)}</time>
                                    <span>{day.isBooked ? "Зает" : "Свободен"}</span>
                                </button>
                            ) : (
                                <div className={dayClass}>
                                    <time dateTime={day.date}>{formatDay(day.date)}</time>
                                    <span>{day.isBooked ? "Зает" : "Свободен"}</span>
                                </div>
                            )}
                        </li>
                    );
                })}
            </ul>

            <div aria-live="polite">
                {error && <p className="text-danger mb-2">{error}</p>}

                {start !== null && end === null && (
                    <p className="mb-2">
                        Начало: {formatDay(days[start].date)}. Избери крайна дата.
                    </p>
                )}

                {numberOfDays > 0 && (
                    <p className="mb-2">
                        {numberOfDays === 1 ? "1 ден" : `${numberOfDays} дни`} ·{" "}
                        <strong>
                            Ориентировъчно {priceFormat.format(numberOfDays * dailyPrice)}
                        </strong>
                    </p>
                )}
            </div>

            {requestUrl && (
                <a className="btn btn-primary" href={requestUrl.href}>
                    Продължи към заявката
                </a>
            )}
        </section>
    );
}

const container = document.getElementById("rental-calendar");

if (container?.dataset.days && container.dataset.dailyPrice) {
    createRoot(container).render(
        <RentalCalendar
            days={JSON.parse(container.dataset.days)}
            dailyPrice={Number(container.dataset.dailyPrice)}
            bookingUrl={container.dataset.bookingUrl || undefined}
        />
    );
}
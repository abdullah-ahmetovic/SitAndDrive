# Sit & Drive: car rental flow

Roles: Customer and Admin.

1. The customer browses cars, filters and sorts them and opens the details and photos of a car.
2. The customer picks dates, checks availability and creates a reservation. The dates must fit the rental length from the settings, the pickup can be from tomorrow to at most a year ahead (whole days, the time is ignored), and the customer cannot hold two reservations for the same days. The search, the availability check and the reservation use the same period rules (`RentalPeriodRules`). The car's daily price is saved with the reservation.
3. The admin approves or rejects the reservation. An approval checks again that the pickup date has not passed, that the car is active and that no other approved reservation takes the same days. An earlier rental of the car that is past its return day and not closed blocks the approval too, with a warning: the car has not come back. Both decisions save who made them and when.
4. The customer can cancel the reservation until the pickup day starts (00:00 in BiH). A cancellation later than the configured number of hours before that is marked as late for the admin. If the customer does not come for an approved car, the admin marks the reservation as not picked up (from the pickup day on): it is closed without an invoice and the car is free again.
5. The admin closes the rental and the invoice is created. The customer pays only the days the car was used (at least 1 day), at the price saved with the reservation, and a late return adds the extra days. The real return day is saved with the reservation and shown in the lists. Until the rental is closed, the car stays taken, also after the planned return day.
6. The invoice is available as a PDF report. It keeps the car and customer data from the moment it was issued, so a later change of the car or the customer does not change it.
7. The customer chooses the payment currency (KM, EUR...) before paying, and the admin records the payment. The admin confirms the amount and currency shown; if the rate or the currency changed in the meantime, the payment is refused and the new amount is shown. The currency, the amount and the applied rate are saved with it. An invoice can be paid only once.
8. The admin can refund all or part of the payment, in the payment currency. In KM a refund is the same share of the paid KM as of the paid amount, so all refunds together never return more KM than were paid.
9. The customer rates and reviews the closed rental.

The admin also manages the cars (photos with a main photo, CSV import and export), and has a dashboard, the exchange rate list and the application settings. A car that has reservations cannot be deleted; it can be marked inactive instead, and its manufacturer, model and VIN can no longer change.

If two requests change the same reservation, invoice, car or customer at the same moment (two admins, a double click), only the first one is saved and the other gets "try again" (409); each of these rows has a `Version` that grows on every save.

Days (pickup, return, "today") are calendar days in Bosnia and Herzegovina, so a day starts at 00:00 here and not at 00:00 UTC. Moments (when a reservation was made, approved or paid) are saved in UTC and shown in local time.

Each step is tracked as an issue on the GitHub Project board.

Documents in this folder:

- `er-dijagram.png`: ER diagram of the database (tables, primary and foreign keys, relations).
- `slicne-aplikacije/`: screenshots of similar applications and what was taken from them.
- `screenshots/`: screenshots of the app screens. Each file name starts with the number of the issue the screen belongs to (e.g. `17-provjera-dostupnosti-i-rezervacija.png`). They were taken on a fresh database with the development demo data; the car photos are test images.

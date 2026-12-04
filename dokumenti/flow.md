# Sit & Drive: car rental flow

Roles: Customer and Admin.

1. The customer browses cars, filters and sorts them and opens the details and photos of a car.
2. The customer picks dates, checks availability and creates a reservation. The dates must fit the rental length from the settings, the pickup can be at most a year ahead, and the customer cannot hold two reservations for the same days. The car's daily price is saved with the reservation.
3. The admin approves or rejects the reservation. An approval checks again that the pickup date has not passed, that the car is active and that no other approved reservation takes the same days. Both decisions save who made them and when.
4. The customer can cancel the reservation until pickup. A cancellation later than the configured number of hours before pickup is marked as late for the admin.
5. The admin closes the rental and the invoice is created. The customer pays only the days the car was used (at least 1 day), at the price saved with the reservation, and a late return adds the extra days.
6. The invoice is available as a PDF report.
7. The customer chooses the payment currency (KM, EUR...) before paying, and the admin records the payment. The currency, the amount and the applied rate are saved with it. An invoice can be paid only once.
8. The admin can refund all or part of the payment, in the payment currency and with the payment rate.
9. The customer rates and reviews the closed rental.

The admin also manages the cars (photos with a main photo, CSV import and export), and has a dashboard, the exchange rate list and the application settings. A car that has reservations cannot be deleted; it can be marked inactive instead.

Each step is tracked as an issue on the GitHub Project board.

Documents in this folder:

- `er-dijagram.png`: ER diagram of the database (tables, primary and foreign keys, relations).
- `slicne-aplikacije/`: screenshots of similar applications and what was taken from them.

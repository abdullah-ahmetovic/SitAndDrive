# Sit & Drive: car rental flow

Roles: Customer and Admin.

1. The customer browses cars, filters them and opens the details of a car.
2. The customer picks dates, checks availability and creates a reservation.
3. The admin approves or rejects the reservation.
4. The customer can cancel the reservation until pickup. A cancellation later than the configured number of hours before pickup is marked as late for the admin.
5. The admin closes the rental and the invoice is created. The customer pays only the days the car was used (at least 1 day), and a late return adds the extra days.
6. The invoice is available as a PDF report.
7. The customer chooses the payment currency (KM, EUR...) before paying, and the admin records the payment. The currency, the amount and the applied rate are saved with it.
8. The admin can refund all or part of the payment, in the payment currency and with the payment rate.
9. The customer rates and reviews the closed rental.

The admin also has a dashboard, the exchange rate list and the application settings.

Each step is tracked as an issue on the GitHub Project board.

Documents in this folder:

- `er-dijagram.png`: ER diagram of the database (tables, primary and foreign keys, relations).
- `slicne-aplikacije/`: screenshots of similar applications and what was taken from them.

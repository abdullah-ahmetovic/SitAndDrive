import { Injectable } from '@angular/core';
import { MatPaginatorIntl } from '@angular/material/paginator';

/** Bosnian texts for every Material paginator ("Items per page", "1 – 10 of 20"). */
@Injectable()
export class BsPaginatorIntl extends MatPaginatorIntl {
  override itemsPerPageLabel = 'Po stranici:';
  override nextPageLabel = 'Sljedeća stranica';
  override previousPageLabel = 'Prethodna stranica';
  override firstPageLabel = 'Prva stranica';
  override lastPageLabel = 'Zadnja stranica';

  override getRangeLabel = (page: number, pageSize: number, length: number): string => {
    if (length === 0 || pageSize === 0) {
      return `0 od ${length}`;
    }
    const start = page * pageSize;
    const end = Math.min(start + pageSize, length);
    return `${start + 1} – ${end} od ${length}`;
  };
}

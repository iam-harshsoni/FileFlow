import { TestBed } from '@angular/core/testing';
import { DocumentServiceTs } from './document.service.ts';

describe('DocumentServiceTs', () => {
  let service: DocumentServiceTs;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(DocumentServiceTs);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});

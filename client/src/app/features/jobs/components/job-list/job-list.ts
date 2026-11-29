import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { JobService } from '../../services/job.service';
import { ListJobResponse } from '../../models/job.model';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { problemMessage } from '../../../../shared/http/problem-message';

@Component({
  imports: [ReactiveFormsModule, RouterLink],
  selector: 'app-job-list',
  styleUrl: './job-list.css',
  templateUrl: './job-list.html',
})
export class JobList implements OnInit {
   
    private readonly jobService = inject(JobService);

    readonly searchControl = new FormControl('', { nonNullable: true });
    readonly jobs        = signal<ListJobResponse[]>([]);
    readonly isLoading   = signal<boolean>(true);
    readonly serverError = signal<string | null>(null);

    readonly totalJobs      = computed(() => this.jobs().length);
    readonly hasActiveQuery = computed(() => this.searchControl.value.trim().length > 0);
    
    constructor() {
        this.searchControl.valueChanges
            .pipe(
                debounceTime(300),
                distinctUntilChanged(),
                takeUntilDestroyed(),
            )
            .subscribe(search => {
                void this.loadJobs(search);
            });
    }
    
    ngOnInit(): void {
        void this.loadJobs();
    }

    async loadJobs(search = this.searchControl.value): Promise<void> {
        this.isLoading.set(true);
        this.serverError.set(null);

        try {
            const response = await this.jobService.list({ search });
            this.jobs.set(response);
        } catch (error) {
            this.serverError.set(problemMessage(error));
        } finally {
            this.isLoading.set(false);
        }
    }

    clearSearch(): void {
        this.searchControl.setValue('');
    }
}

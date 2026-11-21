import { Routes } from '@angular/router';

export const routes: Routes = [
    {
        path:'',
        pathMatch: 'full',
        redirectTo: 'jobs/new',
    },
    {
        path: 'jobs/new',
        loadChildren: () => 
            import('./features/jobs/jobs.routes')
                .then(x=>x.JOBS_ROUTES),
    },
    {
        path: '**',
        redirectTo: 'jobs/new'
    }
];

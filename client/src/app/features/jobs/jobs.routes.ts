import { Routes } from "@angular/router";

export const JOBS_ROUTES: Routes = [
    {
        path: 'new',
        loadComponent : () =>
            import("./components/job-form/job-form").then(m=>m.JobForm),
        title:'Create Job',
    },
    {
        path: ':id',
        loadComponent: () =>
            import("./components/job-form/job-form").then(m => m.JobForm),
        title: 'Edit Job',
    },
    {
        path:'',
        loadComponent : () => 
            import("./components/job-list/job-list").then(x=>x.JobList),
        title: 'List'
    }
];
import { Routes } from "@angular/router";

export const JOBS_ROUTES: Routes = [

    {
        path: '',
        loadComponent : () =>
            import("./components/job-form/job-form")
            .then(m=>m.JobForm),
        title:'Create Job'

    }

];
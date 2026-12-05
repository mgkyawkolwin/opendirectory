I want to generate react native application with restful backend api and mysql db.
The app is called Open Business Directory which allow public users to view business information for business around the world.
Registered users will be able to submit their business, favorites business, like, rate with optional comment.

Mobile App Requirement
- easy to use, but professional look
- dark mode support
- localized string for all screen labels and controls, in Myanmar and English
- all listing should implement pull-down-refresh and lazy loading
- all drop down list should display slide up dialog, rather than center screen popup or dialog
- registration support manual, facebook, gmail
- each page data load should insert page activity log in api side, for page access activity report

API Requirement
- dotnet 10 mvc api
- restful api
- enterprise level coding standard with proper designs including but not limited to design patterns, best design principals, multilevel logging, dependency injection, services, etc.
- optimistic concurrency control

DB Requirement
- mysql
- guid primary key
- triggers for every table to use as a table data log for audit purposes


Admin Portal
- asp.net mvc portal for system admin
- admin should enable/disable/edit users/listing
- all listing page should use paginated table and filter form


# document-search-gui Specification

## Purpose
TBD - created by archiving change add-document-fulltext-search. Update Purpose after archive.
## Requirements
### Requirement: Search bar on document index page
The system SHALL render a search input form on the document index page (`/`) that submits a GET request to `/search?q=<query>`.

#### Scenario: Search bar is visible on index page
- **WHEN** a user loads the document index page (`/`)
- **THEN** the system SHALL display a text input field and a submit button labelled "Search"

#### Scenario: Submitting a search query navigates to search results
- **WHEN** a user types a query into the search bar and submits the form
- **THEN** the system SHALL redirect the browser to `/search?q=<encoded-query>` as a GET request

#### Scenario: Submitting an empty search query
- **WHEN** a user submits the search form with an empty or whitespace-only query
- **THEN** the system SHALL NOT navigate away from the index page and SHALL display an inline validation message "Please enter a search term"

### Requirement: Dedicated search results page
The system SHALL provide a Razor Page at route `/search` that accepts a `q` query parameter and displays matching documents.

#### Scenario: Display search results for a valid query
- **WHEN** a user navigates to `/search?q=<query>` with a non-empty query
- **THEN** the system SHALL display a list of matching documents, each showing: filename (linked to `/view/<id>`), document type, status badge, confidence score, and a text snippet (≤200 chars) from the matched content

#### Scenario: Display result count
- **WHEN** a user navigates to `/search?q=<query>` with a non-empty query
- **THEN** the system SHALL display the total number of matching documents (e.g., "Found 5 results for "invoice"")

#### Scenario: No results found
- **WHEN** a user navigates to `/search?q=<query>` and no documents match
- **THEN** the system SHALL display the message "No documents found for '<query>'" and a link to return to the index page

#### Scenario: Empty or missing query parameter
- **WHEN** a user navigates to `/search` without a `q` parameter or with a blank `q`
- **THEN** the system SHALL display the search form with a message "Enter a term to search documents" and SHALL NOT attempt any search

#### Scenario: Pagination — navigate to next page
- **WHEN** the search returns more than 20 results
- **THEN** the system SHALL display a "Next" link pointing to `/search?q=<query>&offset=20` and the current page SHALL show the first 20 results

#### Scenario: Pagination — navigate to previous page
- **WHEN** a user is on a search results page with `offset > 0`
- **THEN** the system SHALL display a "Previous" link pointing to the prior page offset

#### Scenario: Back navigation from search results
- **WHEN** a user is on the search results page
- **THEN** the system SHALL display a "← Back to Documents" link that navigates to `/`


# Seznam Webmaster – administrator guide

**English** · [Čeština](NAVOD.md)

The **Seznam Webmaster** module connects your website with Seznam.cz, the Czech search engine. It can:

- **verify your ownership of the website** in Seznam Webmaster (it adds a verification code to the pages),
- **show indexing statistics**: how many pages Seznam has discovered, stored and added to its search results, and how many have errors,
- **notify Seznam of new, changed and removed pages** through the IndexNow service, without waiting for the crawler.

Technical details for developers are in [README.md](README.md).

---

## 1. Before you start

You need:

- access to the admin with the **Administrator** role (or the permission from chapter 5),
- a Seznam.cz account and your website added to [Seznam Webmaster](https://reporter.seznam.cz/wm/),
- the **Seznam Webmaster** feature enabled on the **Features** page; **Sitemaps** is enabled along with it.

## 2. Verify the website

1. In Seznam Webmaster, add the website and choose the **meta tag** verification method.
2. Copy only the value of the `content` attribute (a long code).
3. In the admin, open **Settings → Seznam Webmaster**.
4. Paste the code into **Verification code (meta tag)** and click **Save**.
5. Complete the verification in Seznam Webmaster.

## 3. Settings

Open **Settings → Seznam Webmaster**.

| Field | What to enter |
| --- | --- |
| **Verification code (meta tag)** | The code from chapter 2. |
| **Seznam Reporter API key** | The key from Seznam Webmaster, **API** section. Needed only for statistics. It is stored encrypted and not displayed again. Leave the field empty to keep the saved key. After moving the website to another server, enter it again. |
| **Remove the saved API key** | Shown only when a key is saved. Select it and save to remove the key. |
| **IndexNow key** | Click **Generate** and then **Save**. You can also enter your own string of 8 to 128 characters (letters without diacritics, digits, hyphens). You do not register it anywhere. Do not change an existing key unless you have to. |
| **Submit URLs for indexing automatically** | When on, the URL is sent to Seznam whenever a page with its own URL is published, unpublished or deleted. |

After saving, `https://your-site/KEY.txt` shows the key. Seznam verifies it there.

If you use scheduled publishing or the website runs behind a proxy, also fill in the **Base URL** in **Settings → General**.

## 4. Common tasks

Everything is in **Tools → Analytics → Seznam Webmaster → Dashboard**.

- **View statistics.** The table shows the current state and the chart shows the development over time. Pages that Seznam reports as having an error are listed at the bottom. Data is loaded at most once an hour; **Refresh** loads it immediately. For a newly verified website, it can take several days before Seznam has any data.
- **Submit one page.** Enter its full URL in **IndexNow – submit a URL** and click **Submit**. Only pages of your own website are accepted.
- **Submit the whole website.** Click **Submit all sitemaps**. Do this once after launch or a major change, not repeatedly.

With automatic submission on, you do not have to do anything for ordinary content changes. When a page URL changes, the
original one is reported as well. Changes to widgets, menus and templates are not reported.

A submission is a notification, not a guarantee. Seznam decides whether and when a page appears in the results.

## 5. Permissions

A single permission protects the whole module. It is listed under its Czech name **Spravovat Seznam Webmaster** (Manage
Seznam Webmaster). The Administrator role has it by default; grant it to others on the **Roles** page. Editors do not
need it for automatic submission.

## 6. Troubleshooting

| Problem | What to check |
| --- | --- |
| Seznam does not verify the website | View the source of the home page (Ctrl+U) and look for `seznam-wmt`. The settings must contain only the `content` value, not the whole tag. |
| Seznam rejected the API key (HTTP 401) | Copy the key again from the **API** section, paste it and save. The same applies after moving or restoring the website on another server. |
| The API key is valid, but there is no data | Nothing to fix, wait a few days. Check that the website is verified in Seznam Webmaster. |
| Seznam could not verify the IndexNow key (HTTP 403) | Open the address from the message. It must show the key. If it points to another website, correct the **Base URL**. |
| Seznam rejected the addresses (HTTP 422) | The addresses belong to a different website than the key. Check the **Base URL**. A website on `localhost` is always rejected. |
| Too many requests (HTTP 429) | Wait and try again later. |
| The sitemap could not be downloaded or read | Check that the sitemap opens in a browser and that the **Base URL** is correct. |
| The submit buttons are disabled | The IndexNow key is missing, or there are no enabled sitemaps. |
| A scheduled page was not reported | Fill in the **Base URL** in **Settings → General**. |

Failures of automatic submission are not shown to editors. They are written to the application log.

cd D:\Development_New\HHS\Repo\BARDA.BDR

#Switch to Dev Branch
git checkout Sprint-Dev

pac auth create -u https://sprintdev.crm9.dynamics.com
#pac auth create -u https://bardasprinttest.crm9.dynamics.com

#pac paportal list
git pull
pac powerpages download --path Portal -id 7b138792-1090-45b6-9241-8f8d96d8c372 --overwrite
git add .
git commit -m "Downloaded latest from Sprint-Dev"
git push

#Switch to the Test Brach
git checkout Sprint-Test

#Merge from Dev to Test
git pull
git merge -Xtheirs Sprint-Dev
git add .
git commit -m "Updated from Sprint-Dev"
git push

#Connect to Test
pac auth create -u https://bardasprinttest.crm9.dynamics.com

#Upload to Test
pac paportal upload --path Portal/barda-portal --deploymentProfile sprinttest

#Hello World
